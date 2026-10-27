using IchiEShop.Inventory.Application.DTOs;
using IchiEShop.Inventory.Application.Services;
using IchiEShop.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Test.Services;

/// <summary>Sprint C4 (CNPM FR-10) — từ microservice G3 chạy trong Inventory service: nhập kho, điều chỉnh tồn có lịch sử.</summary>
public class StockServiceTests
{
    private static (InventoryTestDb Db, StockService Svc, RecordingNotifier Notifier) Create()
    {
        var db = InventoryTestDb.Create();
        var notifier = new RecordingNotifier();
        return (db, new StockService(db, notifier), notifier);
    }

    [Fact]
    public async Task Import_IncreasesStock_RecordsMovement_NotifiesNewVersion()
    {
        var (db, svc, notifier) = Create();
        db.AddProduct(1, 10);
        db.Suppliers.Add(new Supplier { Id = 3, Name = "Bandai Namco VN" });
        db.SaveChanges();

        var m = await svc.ImportAsync(new StockImportDto { ProductId = 1, Quantity = 5, SupplierId = 3, UnitCost = 250_000m, Note = " HĐ 001 " }, "Admin (Admin)");

        Assert.Equal(15, db.Products.Single().Quantity);
        Assert.Equal(("Import", 5, 10, 15), (m.Type, m.Quantity, m.StockBefore, m.StockAfter));
        Assert.Equal("Bandai Namco VN", m.SupplierName);
        Assert.Equal("HĐ 001", m.Note);
        Assert.Equal("Admin (Admin)", m.CreatedBy);
        Assert.Equal((1, 15, 1L), Assert.Single(notifier.Changes));
    }

    [Fact]
    public async Task Adjust_SetsActualCount_NegativeDeltaRecorded_ReasonRequired()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1, 10);

        await Assert.ThrowsAsync<BusinessException>(() => svc.AdjustAsync(new StockAdjustDto { ProductId = 1, NewQuantity = 7, Reason = " " }, "A"));
        var m = await svc.AdjustAsync(new StockAdjustDto { ProductId = 1, NewQuantity = 7, Reason = "Hộp móp" }, "A");

        Assert.Equal(7, db.Products.Single().Quantity);
        Assert.Equal(-3, m.Quantity);
        await Assert.ThrowsAsync<BusinessException>(() => svc.AdjustAsync(new StockAdjustDto { ProductId = 1, NewQuantity = 7, Reason = "x" }, "A"));
    }

    [Fact]
    public async Task ProductWithVariants_RequiresVariant_AndTotalIsSumOfActive()
    {
        var (db, svc, notifier) = Create();
        db.AddProduct(1, 0, null, (11, "Standard", 4, true), (12, "Limited", 1, true), (13, "Cũ", 9, false));

        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 1, Quantity = 2 }, "A"));
        var m = await svc.ImportAsync(new StockImportDto { ProductId = 1, VariantId = 12, Quantity = 2 }, "A");

        Assert.Equal(3, db.Variants.Single(v => v.VariantId == 12).Quantity);
        Assert.Equal(7, notifier.Changes.Single().Total);   // 4 + 3, biến thể đang ẩn không tính
        Assert.Equal("Limited", m.VariantName);
    }

    [Fact]
    public async Task UnknownProductOrSupplier_OrForeignVariant_OrDeletedProduct_Rejected()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1);
        db.AddProduct(2, 0, null, (21, "X", 1, true));
        var deleted = db.AddProduct(3);
        deleted.IsDeleted = true;
        db.SaveChanges();

        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 9999, Quantity = 1 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 1, Quantity = 1, SupplierId = 9999 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 1, VariantId = 21, Quantity = 1 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 1, Quantity = 0 }, "A"));
        await Assert.ThrowsAsync<BusinessException>(() => svc.ImportAsync(new StockImportDto { ProductId = 3, Quantity = 1 }, "A"));
    }

    [Fact]
    public async Task Movements_NewestFirst_FilterByTypeAndProduct_WithNames()
    {
        var (db, svc, _) = Create();
        db.AddProduct(1, 10);
        db.AddProduct(2, 10);
        await svc.ImportAsync(new StockImportDto { ProductId = 1, Quantity = 1 }, "A");
        await svc.AdjustAsync(new StockAdjustDto { ProductId = 1, NewQuantity = 5, Reason = "kiểm kê" }, "A");
        await svc.ImportAsync(new StockImportDto { ProductId = 2, Quantity = 2 }, "A");

        var all = await svc.GetMovementsAsync(new StockMovementQuery());
        Assert.Equal(3, all.TotalItems);
        Assert.Equal("SP 2", all.Items[0].ProductName);
        Assert.Single((await svc.GetMovementsAsync(new StockMovementQuery { Type = "Adjust" })).Items);
        Assert.Equal(2, (await svc.GetMovementsAsync(new StockMovementQuery { ProductId = 1 })).TotalItems);
    }
}
