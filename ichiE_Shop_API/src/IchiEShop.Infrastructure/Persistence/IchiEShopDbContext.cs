using IchiEShop.Entity.Models;
using IchiEShop.Messaging;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Infrastructure.Persistence;

public class IchiEShopDbContext : DbContext
{
    public IchiEShopDbContext(DbContextOptions<IchiEShopDbContext> options)
        : base(options)
    {
    }

    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Series> Series => Set<Series>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogPostImage> BlogPostImages => Set<BlogPostImage>();
    public DbSet<ConsignmentItem> ConsignmentItems => Set<ConsignmentItem>();
    public DbSet<ConsignmentImage> ConsignmentImages => Set<ConsignmentImage>();
    public DbSet<ContactRequest> ContactRequests => Set<ContactRequest>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<StaticPage> StaticPages => Set<StaticPage>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseCollation("Vietnamese_CI_AS");

        // Bản sao tài khoản từ Identity service (microservice G2) — xem UserAccount. Các bảng khác chỉ giữ UserId dạng
        // nvarchar(450) như trước (không khóa ngoại, vì tài khoản gốc nằm ở CSDL khác).
        builder.Entity<UserAccount>(e =>
        {
            e.ToTable("UserDirectory");
            e.Property(x => x.Id).HasMaxLength(450);
            e.Property(x => x.UserName).HasMaxLength(256);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Role).HasMaxLength(30);
            e.Property(x => x.Status).HasMaxLength(30);
            e.Property(x => x.SecurityStamp).HasMaxLength(256);
        });

        builder.Entity<Address>(e =>
        {
            e.Property(x => x.RecipientName).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Province).HasMaxLength(100);
            e.Property(x => x.District).HasMaxLength(100);
            e.Property(x => x.Ward).HasMaxLength(100);
            e.Property(x => x.AddressLine).HasMaxLength(255);
            e.Property(x => x.IsDefault).HasDefaultValue(false);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
        });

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

        builder.Entity<Supplier>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.ContactGroup).HasMaxLength(150);
            e.Property(x => x.Address).HasMaxLength(255);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Country).HasMaxLength(100);
            e.Property(x => x.Status).HasMaxLength(30).HasDefaultValue("Active");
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
            e.HasOne(x => x.Supplier).WithMany(s => s.Products)
                .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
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

        builder.Entity<StockMovement>(e =>
        {
            e.Property(x => x.Type).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.CreatedBy).HasMaxLength(150);
            e.HasOne(x => x.Product).WithMany()
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Supplier).WithMany()
                .HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.ProductId, x.CreatedAt });
        });

        builder.Entity<Wishlist>(e =>
        {
            e.HasKey(x => new { x.UserId, x.ProductId });
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasOne(x => x.Product).WithMany()
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Coupon>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.Description).HasMaxLength(255);
            e.Property(x => x.DiscountType).HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Active");
            e.Property(x => x.DiscountValue).HasPrecision(18, 2);
            e.Property(x => x.MinOrderAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.UsedCount).HasDefaultValue(0);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Code).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Coupons_Type", "[DiscountType] IN ('Amount','Percent')"));
        });

        builder.Entity<Order>(e =>
        {
            e.Property(x => x.OrderCode).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.RecipientName).HasMaxLength(100);
            e.Property(x => x.RecipientEmail).HasMaxLength(150);
            e.Property(x => x.RecipientPhone).HasMaxLength(20);
            e.Property(x => x.ShippingAddress).HasMaxLength(255);
            e.Property(x => x.PaymentMethod).HasMaxLength(20).IsUnicode(false).HasDefaultValue("COD");
            e.Property(x => x.PaymentStatus).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Unpaid");
            e.Property(x => x.OrderStatus).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Pending");
            e.Property(x => x.Subtotal).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.ShippingFee).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.GrandTotal).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.OrderCode).IsUnique();
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Coupon).WithMany(c => c.Orders)
                .HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Orders_Total", "[GrandTotal] = [Subtotal] + [ShippingFee] - [DiscountAmount]"));
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<OrderItem>(e =>
        {
            e.Property(x => x.ProductName).HasMaxLength(220);
            e.Property(x => x.SKU).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.LineTotal).HasPrecision(18, 2)
                .HasComputedColumnSql("[Quantity] * [UnitPrice]", stored: true);
            e.HasOne(x => x.Order).WithMany(o => o.Items)
                .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Product).WithMany()
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.VariantName).HasMaxLength(150);
            // Không đặt FK cho VariantId/ConsignmentItemId: biến thể có thể bị xóa sau khi bán, đơn vẫn giữ tên chụp lại.
            e.HasIndex(x => x.ConsignmentItemId);
        });

        builder.Entity<OrderStatusHistory>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(50);
            e.Property(x => x.Note).HasMaxLength(255);
            e.Property(x => x.IsEstimated).HasDefaultValue(false);
            e.HasOne(x => x.Order).WithMany(o => o.Histories)
                .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Review>(e =>
        {
            e.Property(x => x.AuthorName).HasMaxLength(100);
            e.Property(x => x.Content).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Approved");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.HasOne(x => x.Product).WithMany(p => p.Reviews)
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] >= 1 AND [Rating] <= 5"));
        });

        builder.Entity<BlogCategory>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(120);
            e.Property(x => x.Slug).HasMaxLength(120).IsUnicode(false);
            e.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        builder.Entity<BlogPost>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(255);
            e.Property(x => x.Slug).HasMaxLength(255).IsUnicode(false);
            e.Property(x => x.Excerpt).HasMaxLength(500);
            e.Property(x => x.Thumbnail).HasMaxLength(255);
            e.Property(x => x.AuthorName).HasMaxLength(100);
            e.Property(x => x.Source).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Team");
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Draft");
            e.Property(x => x.SubmitterName).HasMaxLength(100);
            e.Property(x => x.SubmitterContact).HasMaxLength(150);
            e.Property(x => x.ReadMinutes).HasDefaultValue(3);
            e.Property(x => x.ViewCount).HasDefaultValue(0);
            e.Property(x => x.IsFeatured).HasDefaultValue(false);
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.Category).WithMany(c => c.Posts)
                .HasForeignKey(x => x.BlogCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_BlogPosts_Source", "[Source] IN ('Team','Community')");
                t.HasCheckConstraint("CK_BlogPosts_Status", "[Status] IN ('Draft','Pending','Published','Rejected')");
            });
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<BlogPostImage>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.HasOne(x => x.Post).WithMany(p => p.Images)
                .HasForeignKey(x => x.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ConsignmentItem>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(220);
            e.Property(x => x.CategoryCode).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.Condition).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.ConditionLabel).HasMaxLength(50);
            e.Property(x => x.SellerName).HasMaxLength(100);
            e.Property(x => x.SellerContact).HasMaxLength(150);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.BaseProductSlug).HasMaxLength(250).IsUnicode(false);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("PendingPricing");
            e.Property(x => x.OriginalPrice).HasPrecision(18, 2);
            e.Property(x => x.UsedPrice).HasPrecision(18, 2);
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Consignment_Condition", "[Condition] IN ('like-new','good','painted','missing')");
                t.HasCheckConstraint("CK_Consignment_Status", "[Status] IN ('PendingPricing','Selling','Sold','Rejected')");
            });
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<ConsignmentImage>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.HasOne(x => x.Item).WithMany(i => i.Images)
                .HasForeignKey(x => x.ConsignmentItemId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ContactRequest>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Subject).HasMaxLength(150);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("New");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.AssignedTo).HasMaxLength(450);
            e.HasIndex(x => x.AssignedTo);
            e.ToTable(t => t.HasCheckConstraint("CK_ContactRequests_Status", "[Status] IN ('New','Processing','Resolved')"));
        });

        builder.Entity<Banner>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.Property(x => x.Alt).HasMaxLength(255);
            e.Property(x => x.LinkUrl).HasMaxLength(255);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.Property(x => x.IsActive).HasDefaultValue(true);
        });

        builder.Entity<StaticPage>(e =>
        {
            e.Property(x => x.Slug).HasMaxLength(120).IsUnicode(false);
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Title).HasMaxLength(150);
            e.Property(x => x.Summary).HasMaxLength(300);
            e.Property(x => x.UpdatedBy).HasMaxLength(150);
            e.Property(x => x.Position).HasDefaultValue(0);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
        });

        builder.AddIchiEMessagingTables();   // Transactional Outbox/Inbox của MassTransit
    }
}
