using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IchiEShop.Catalog.Infrastructure.Persistence;

/// <summary>Cho lệnh <c>dotnet ef migrations add … --project src/Services/Catalog/IchiEShop.Catalog.Infrastructure</c>.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseSqlServer("Server=localhost;Database=IchiE_Catalog;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);
}
