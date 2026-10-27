using IchiEShop.Inventory.Application.Interfaces;
using IchiEShop.Inventory.Domain;
using IchiEShop.Messaging;
using IchiEShop.UserDirectory;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Inventory.Infrastructure.Persistence;

/// <summary>CSDL riêng của Inventory service (<c>IchiE_Inventory</c>): tồn kho, lịch sử, nhà cung cấp, phiếu giữ hàng theo đơn,
/// bản sao tài khoản (kiểm phiên), bảng outbox/inbox của MassTransit.</summary>
public class InventoryDbContext : DbContext, IInventoryDbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public DbSet<InventoryProduct> Products => Set<InventoryProduct>();
    public DbSet<InventoryVariant> Variants => Set<InventoryVariant>();
    public DbSet<StockMovement> Movements => Set<StockMovement>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<StockReservation> Reservations => Set<StockReservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.UseCollation("Vietnamese_CI_AS");

        builder.Entity<InventoryProduct>(e =>
        {
            e.ToTable("StockProducts");
            e.HasKey(x => x.ProductId);
            e.Property(x => x.ProductId).ValueGeneratedNever();   // Id lấy từ danh mục
            e.Property(x => x.Name).HasMaxLength(220);
            e.Property(x => x.Sku).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.Ignore(x => x.HasVariants);
            e.Ignore(x => x.TotalQuantity);
            e.HasMany(x => x.Variants).WithOne(v => v.Product).HasForeignKey(v => v.ProductId);
            e.HasIndex(x => x.SupplierId);
        });

        builder.Entity<InventoryVariant>(e =>
        {
            e.ToTable("StockVariants");
            e.HasKey(x => x.VariantId);
            e.Property(x => x.VariantId).ValueGeneratedNever();
            e.Property(x => x.Label).HasMaxLength(130);
            e.Property(x => x.Sku).HasMaxLength(60).IsUnicode(false);
        });

        builder.Entity<StockMovement>(e =>
        {
            e.ToTable("StockMovements");
            e.Property(x => x.Type).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.Reference).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasIndex(x => new { x.ProductId, x.CreatedAt });
            e.HasIndex(x => x.CreatedAt);
        });

        builder.Entity<Supplier>(e =>
        {
            e.ToTable("Suppliers");
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.ContactGroup).HasMaxLength(150);
            e.Property(x => x.Address).HasMaxLength(255);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Country).HasMaxLength(100);
            e.Property(x => x.Status).HasMaxLength(30);
        });

        builder.Entity<StockReservation>(e =>
        {
            e.ToTable("StockReservations");
            e.HasKey(x => x.OrderId);
            e.Property(x => x.OrderId).ValueGeneratedNever();   // Id đơn ở Core
            e.Property(x => x.OrderCode).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.FailReason).HasMaxLength(300);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.OrderId);
        });
        builder.Entity<StockReservationLine>(e => e.ToTable("StockReservationLines"));

        builder.AddUserDirectory();
        builder.AddIchiEMessagingTables();
    }
}
