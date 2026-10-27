using IchiEShop.Inventory.Application.DTOs;
using IchiEShop.Inventory.Application.Services;

namespace IchiEShop.Inventory.Test.Services;

/// <summary>Nhà cung cấp (chuyển từ Core sang Inventory service ở microservice G3).</summary>
public class SupplierServiceTests
{
    private static SaveSupplierDto Sup(string name = "Bandai", string? status = null) => new()
    {
        Name = name, ContactGroup = "Gunpla", Country = "Nhật Bản", Status = status
    };

    [Fact]
    public async Task Create_DefaultsStatus_AndPersists()
    {
        var svc = new SupplierService(InventoryTestDb.Create());
        var created = await svc.CreateAsync(Sup());
        Assert.Equal("Đang nhập", created.Status);
        Assert.Single(await svc.GetAllAsync());
    }

    [Fact]
    public async Task Create_InvalidStatus_Throws() =>
        await Assert.ThrowsAsync<BusinessException>(() => new SupplierService(InventoryTestDb.Create()).CreateAsync(Sup(status: "Whatever")));

    [Fact]
    public async Task Create_DuplicateName_Throws()
    {
        var svc = new SupplierService(InventoryTestDb.Create());
        await svc.CreateAsync(Sup());
        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(Sup()));
    }

    [Fact]
    public async Task Update_ChangesFields()
    {
        var svc = new SupplierService(InventoryTestDb.Create());
        var s = await svc.CreateAsync(Sup());
        var dto = Sup("Bandai Namco", "Tạm dừng");
        dto.Email = "a@b.vn";

        var updated = await svc.UpdateAsync(s.Id, dto);

        Assert.Equal(("Bandai Namco", "Tạm dừng", "a@b.vn"), (updated!.Name, updated.Status, updated.Email));
    }

    [Fact]
    public async Task Delete_UsedByProduct_Throws_Otherwise_True()
    {
        var db = InventoryTestDb.Create();
        var svc = new SupplierService(db);
        var used = await svc.CreateAsync(Sup("Used"));
        var free = await svc.CreateAsync(Sup("Free"));
        db.AddProduct(1, 1, used.Id);

        await Assert.ThrowsAsync<BusinessException>(() => svc.DeleteAsync(used.Id));
        Assert.True(await svc.DeleteAsync(free.Id));
        Assert.False(await svc.DeleteAsync(free.Id));
    }
}
