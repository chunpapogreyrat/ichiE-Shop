using IchiEShop.Catalog.Domain;
using IchiEShop.Messaging;
using IchiEShop.UserDirectory;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Catalog.Infrastructure.Persistence;

/// <summary>
/// CSDL riêng của Catalog service (<c>IchiE_Catalog</c>): sản phẩm, ảnh, biến thể, danh mục, thương hiệu, series + bản sao
/// tài khoản (kiểm phiên) + bảng outbox/inbox của MassTransit. Cấu hình bảng giữ nguyên như khi còn ở Core.
/// </summary>
public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Series> Series => Set<Series>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.UseCollation("Vietnamese_CI_AS");

        builder.Entity<Category>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(120);
            e.Property(x => x.Slug).HasMaxLength(120).IsUnicode(false);
            e.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
            e.Property(x => x.Icon).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Parent).WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Brand>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Slug).HasMaxLength(120).IsUnicode(false);
            e.Property(x => x.Logo).HasMaxLength(255);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        builder.Entity<Series>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Slug).HasMaxLength(120).IsUnicode(false);
            e.Property(x => x.Icon).HasMaxLength(255);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        builder.Entity<Product>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(220);
            e.Property(x => x.Slug).HasMaxLength(250).IsUnicode(false);
            e.Property(x => x.SKU).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.ShortDescription).HasMaxLength(500);
            e.Property(x => x.Grade).HasMaxLength(30);
            e.Property(x => x.Scale).HasMaxLength(30);
            e.Property(x => x.Material).HasMaxLength(120);
            e.Property(x => x.ProductStatus).HasMaxLength(20).HasDefaultValue("Available");
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.SalePrice).HasPrecision(18, 2);
            e.Property(x => x.OldPrice).HasPrecision(18, 2);
            e.Property(x => x.Rating).HasPrecision(3, 2).HasDefaultValue(0m);
            e.Property(x => x.StockQuantity).HasDefaultValue(0);
            e.Property(x => x.StockVersion).HasDefaultValue(0L);
            e.Property(x => x.IsFeatured).HasDefaultValue(false);
            e.Property(x => x.IsPreOrder).HasDefaultValue(false);
            e.Property(x => x.ReviewCount).HasDefaultValue(0);
            e.Property(x => x.ViewCount).HasDefaultValue(0);
            e.Property(x => x.SoldCount).HasDefaultValue(0);
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.SKU).IsUnique();
            e.HasOne(x => x.Category).WithMany(c => c.Products)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Brand).WithMany(b => b.Products)
                .HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Series).WithMany(s => s.Products)
                .HasForeignKey(x => x.SeriesId).OnDelete(DeleteBehavior.Restrict);
            // Nhà cung cấp thuộc Inventory service: chỉ giữ Id, không khóa ngoại.
            e.HasIndex(x => x.SupplierId);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "[Price] >= 0");
                t.HasCheckConstraint("CK_Products_Rating", "[Rating] >= 0 AND [Rating] <= 5");
                t.HasCheckConstraint("CK_Products_Discount", "[DiscountPercent] IS NULL OR ([DiscountPercent] >= 0 AND [DiscountPercent] <= 100)");
            });
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<ProductImage>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.Property(x => x.IsPrimary).HasDefaultValue(false);
            e.HasOne(x => x.Product).WithMany(p => p.Images)
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.ProductId).IsUnique().HasFilter("[IsPrimary] = 1");
        });

        builder.Entity<ProductVariant>(e =>
        {
            e.Property(x => x.Edition).HasMaxLength(60);
            e.Property(x => x.Color).HasMaxLength(60);
            e.Property(x => x.SKU).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.SalePrice).HasPrecision(18, 2);
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.HasOne(x => x.Product).WithMany(p => p.Variants)
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ProductId, x.Position });
            e.ToTable(t => t.HasCheckConstraint("CK_ProductVariants_Stock", "[StockQuantity] >= 0"));
        });

        builder.AddUserDirectory();
        builder.AddIchiEMessagingTables();
    }
}
