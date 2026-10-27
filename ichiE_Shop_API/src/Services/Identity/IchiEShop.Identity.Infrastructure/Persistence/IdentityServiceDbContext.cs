using IchiEShop.Identity.Domain;
using IchiEShop.Messaging;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Identity.Infrastructure.Persistence;

/// <summary>CSDL riêng của Identity service (<c>IchiE_Identity</c>): bảng ASP.NET Identity + bảng outbox của MassTransit.</summary>
public class IdentityServiceDbContext : IdentityDbContext<AppUser>
{
    public IdentityServiceDbContext(DbContextOptions<IdentityServiceDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseCollation("Vietnamese_CI_AS");

        builder.Entity<AppUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.Avatar).HasMaxLength(255);
            e.Property(x => x.Status).HasMaxLength(30).HasDefaultValue(AccountStatuses.Active);
        });

        builder.AddIchiEMessagingTables();
    }
}
