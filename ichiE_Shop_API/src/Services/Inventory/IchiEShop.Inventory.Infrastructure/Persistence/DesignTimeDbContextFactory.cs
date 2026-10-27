using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IchiEShop.Inventory.Infrastructure.Persistence;

/// <summary>Cho lệnh <c>dotnet ef migrations add … --project src/Services/Inventory/IchiEShop.Inventory.Infrastructure</c>.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlServer("Server=localhost;Database=IchiE_Inventory;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);
}
