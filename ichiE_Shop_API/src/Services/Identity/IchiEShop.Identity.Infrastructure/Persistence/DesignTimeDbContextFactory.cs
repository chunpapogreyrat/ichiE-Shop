using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IchiEShop.Identity.Infrastructure.Persistence;

/// <summary>
/// Cho lệnh <c>dotnet ef migrations add … --project src/Services/Identity/IchiEShop.Identity.Infrastructure</c>: tạo DbContext
/// mà không phải chạy Program (Program đòi khóa ký JWT, RabbitMQ…). Chuỗi kết nối chỉ dùng lúc tạo migration.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<IdentityServiceDbContext>
{
    public IdentityServiceDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<IdentityServiceDbContext>()
            .UseSqlServer("Server=localhost;Database=IchiE_Identity;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);
}
