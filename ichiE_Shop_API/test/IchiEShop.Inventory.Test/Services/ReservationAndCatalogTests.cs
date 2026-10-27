using IchiEShop.Contracts.Catalog;
using IchiEShop.Contracts.Ordering;
using IchiEShop.Inventory.Application.Services;
using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Test.Services;

/// <summary>Saga đặt hàng (microservice G3) — phần của kho: giữ hàng cả đơn hoặc không gì cả, trả hàng khi đơn hủy, mỗi đơn một lần.</summary>
public class ReservationTests
{
    private static (InventoryTestDb Db, ReservationService Svc, RecordingNotifier Notifier) Create()
    {
        var db = InventoryTestDb.Create();
        var notifier = new RecordingNotifier();
        return (db, new ReservationService(db, notifier), notifier);
    }

    private static OrderPlaced Order(int id, params (int ProductId, int? VariantId, int Qty)[] lines) => new()
    {
        OrderId = id,
        OrderCode = "ICE" + id,
        Lines = lines.Select(l => new OrderLine { ProductId = l.ProductId, VariantId = l.VariantId, Quantity = l.Qty, DisplayName = "Món " + l.ProductId }).ToList()
    };

    [Fact]
    public async Task Reserve_EnoughForAllLines_DecrementsAll_RecordsMovementsAndReservation()
    {
        var (db, svc, notifier) = Create();
        db.AddProduct(1, 5);
        db.AddProduct(2, 0, null, (21, "Limited", 3, true));

        Assert.Null(await svc.ReserveAsync(Order(100, (1, null, 2), (2, 21, 1), (1, null, 1))));   // dòng trùng được gộp

        Assert.Equal(2, db.Products.Single(p => p.ProductId == 1).Quantity);
        Assert.Equal(2, db.Variants.Single().Quantity);
        var r = db.Reservations.Include(x => x.Lines).Single();
        Assert.Equal(ReservationStatuses.Reserved, r.Status);
        Assert.Equal(2, r.Lines.Count);
        Assert.All(db.Movements, m => Assert.Equal(("Order", "ICE100"), (m.Type, m.Reference)));
        Assert.Contains(notifier.Changes, c => c.ProductId == 1 && c.Total == 2);
    }

    [Fact]
    public async Task Reserve_OneLineShort_ReservesNothing_ReturnsReason()
    {
        var (db, svc, notifier) = Create();
        db.AddProduct(1, 5);
        db.AddProduct(2, 1);

        var reason = await svc.ReserveAsync(Order(101, (1, null, 2), (2, null, 2)));

        Assert.Contains("không đủ tồn kho", reason);
        Assert.Equal((5, 1), (db.Products.Single(p => p.ProductId == 1).Quantity, db.Products.Single(p => p.ProductId == 2).Quantity));
        Assert.Empty(db.Movements);
        Assert.Empty(notifier.Changes);
        Assert.Equal(ReservationStatuses.Failed, db.Reservations.Single().Status);
    }

    [Theory]
    [InlineData(999, null, "không còn trong kho")]          // sản phẩm kho chưa biết
    [InlineData(2, null, "chọn phiên bản")]                 // có biến thể mà không chọn
    [InlineData(2, 22, "không còn bán")]                    // biến thể đang ẩn
    public async Task Reserve_InvalidLine_Rejected(int productId, int? variantId, string expected)
    {
        var (db, svc, _) = Create();
        db.AddProduct(2, 0, null, (21, "Standard", 5, true), (22, "Cũ", 5, false));
        Assert.Contains(expected, await svc.ReserveAsync(Order(102, (productId, variantId, 1))));
    }

    [Fact]
    public async Task Reserve_SameOrderTwice_DecrementsOnce()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1, 5);
        Assert.Null(await svc.ReserveAsync(Order(103, (1, null, 2))));
        Assert.Null(await svc.ReserveAsync(Order(103, (1, null, 2))));
        Assert.Equal(3, db.Products.Single().Quantity);
    }

    [Fact]
    public async Task Release_ReturnsExactlyReserved_Once()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1, 5);
        db.AddProduct(2, 0, null, (21, "Limited", 3, true));
        await svc.ReserveAsync(Order(104, (1, null, 2), (2, 21, 3)));

        var cancel = new OrderCancelled { OrderId = 104, OrderCode = "ICE104" };
        await svc.ReleaseAsync(cancel);
        await svc.ReleaseAsync(cancel);

        Assert.Equal(5, db.Products.Single(p => p.ProductId == 1).Quantity);
        Assert.Equal(3, db.Variants.Single().Quantity);
        Assert.Equal(2, db.Movements.Count(m => m.Type == MovementTypes.OrderCancel));
        Assert.Equal(ReservationStatuses.Released, db.Reservations.Single().Status);
    }

    [Fact]
    public async Task Release_OfFailedReservation_ChangesNothing()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1, 1);
        await svc.ReserveAsync(Order(105, (1, null, 5)));
        await svc.ReleaseAsync(new OrderCancelled { OrderId = 105, OrderCode = "ICE105" });
        Assert.Equal(1, db.Products.Single().Quantity);
    }

    [Fact]
    public async Task CancelArrivesBeforePlaced_PlacedIsIgnored()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1, 5);
        await svc.ReleaseAsync(new OrderCancelled { OrderId = 106, OrderCode = "ICE106" });
        Assert.NotNull(await svc.ReserveAsync(Order(106, (1, null, 2))));
        Assert.Equal(5, db.Products.Single().Quantity);
    }
}

/// <summary>Đồng bộ thông tin sản phẩm từ danh mục (ProductCatalogChanged): tồn ban đầu chỉ cho sản phẩm / biến thể mới.</summary>
public class CatalogSyncTests
{
    private static ProductCatalogChanged Change(int id, int initial = 0, bool deleted = false, params (int Id, string Label, int Initial, bool Active)[] variants) => new()
    {
        ProductId = id, Name = "SP " + id, Sku = "SKU-" + id, SupplierId = 2, IsDeleted = deleted, InitialStock = initial,
        Variants = variants.Select(v => new CatalogVariant { VariantId = v.Id, Label = v.Label, InitialStock = v.Initial, IsActive = v.Active }).ToList()
    };

    [Fact]
    public async Task NewProduct_GetsInitialStock_ExistingKeepsStock()
    {
        var db = InventoryTestDb.Create();
        var svc = new CatalogSyncService(db, new RecordingNotifier());

        await svc.ApplyAsync(Change(1, initial: 8));
        await svc.ApplyAsync(Change(1, initial: 999) with { Name = "Tên mới" });

        var p = db.Products.Single();
        Assert.Equal((8, "Tên mới", (int?)2), (p.Quantity, p.Name, p.SupplierId));
        var initial = Assert.Single(db.Movements);
        Assert.Equal(("Initial", 8), (initial.Type, initial.Quantity));
    }

    [Fact]
    public async Task Variants_NewGetInitial_RemovedBecomeInactive_DeletedProductFlagged()
    {
        var db = InventoryTestDb.Create();
        var notifier = new RecordingNotifier();
        var svc = new CatalogSyncService(db, notifier);

        await svc.ApplyAsync(Change(1, 0, false, (11, "Standard", 4, true), (12, "Limited", 2, true)));
        await svc.ApplyAsync(Change(1, 0, false, (11, "Standard v2", 50, true)));   // 12 bị xóa khỏi danh mục
        await svc.ApplyAsync(Change(1, 0, true, (11, "Standard v2", 50, true)));

        var p = db.Products.Include(x => x.Variants).Single();
        Assert.True(p.IsDeleted);
        Assert.Equal((4, "Standard v2", true), (p.Variants.Single(v => v.VariantId == 11).Quantity, p.Variants.Single(v => v.VariantId == 11).Label, p.Variants.Single(v => v.VariantId == 11).IsActive));
        Assert.False(p.Variants.Single(v => v.VariantId == 12).IsActive);
        Assert.Equal(4, notifier.Changes.Last().Total);
        Assert.True(notifier.Changes.Select(c => c.Version).SequenceEqual(new long[] { 1, 2, 3 }));
    }
}
