using IchiEShop.Entity.Models;
using IchiEShop.Messaging;
using IchiEShop.UserDirectory;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Infrastructure.Persistence;

public class IchiEShopDbContext : DbContext
{
    public IchiEShopDbContext(DbContextOptions<IchiEShopDbContext> options)
        : base(options)
    {
    }

    public DbSet<Address> Addresses => Set<Address>();
    // Bản sao danh mục từ Catalog service (microservice G4) — xem CatalogProduct.
    public DbSet<CatalogProduct> CatalogProducts => Set<CatalogProduct>();
    public DbSet<CatalogVariant> CatalogVariants => Set<CatalogVariant>();
    public DbSet<CatalogCategory> CatalogCategories => Set<CatalogCategory>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ProductComment> ProductComments => Set<ProductComment>();
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogPostImage> BlogPostImages => Set<BlogPostImage>();
    public DbSet<ConsignmentItem> ConsignmentItems => Set<ConsignmentItem>();
    public DbSet<ConsignmentImage> ConsignmentImages => Set<ConsignmentImage>();
    public DbSet<ContactRequest> ContactRequests => Set<ContactRequest>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<MailCampaign> MailCampaigns => Set<MailCampaign>();
    public DbSet<MailCampaignRecipient> MailCampaignRecipients => Set<MailCampaignRecipient>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<StaticPage> StaticPages => Set<StaticPage>();
    public DbSet<AssistantUsage> AssistantUsages => Set<AssistantUsage>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseCollation("Vietnamese_CI_AS");

        // Bản sao tài khoản từ Identity service (microservice G2) — BuildingBlocks/IchiEShop.UserDirectory. Các bảng khác chỉ
        // giữ UserId dạng nvarchar(450) như trước (không khóa ngoại, vì tài khoản gốc nằm ở CSDL khác).
        builder.AddUserDirectory();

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

        // ---- Bản sao danh mục (microservice G4): sản phẩm / danh mục gốc ở Catalog service (CSDL IchiE_Catalog). Các bảng
        // của Core (đơn, đánh giá, yêu thích) chỉ giữ ProductId, không khóa ngoại sang bản sao — sự kiện có thể tới sau.
        builder.Entity<CatalogProduct>(e =>
        {
            e.ToTable("CatalogProducts");
            e.Property(x => x.Id).ValueGeneratedNever();   // Id lấy từ Catalog
            e.Property(x => x.Name).HasMaxLength(220);
            e.Property(x => x.Slug).HasMaxLength(250).IsUnicode(false);
            e.Property(x => x.SKU).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.ShortDescription).HasMaxLength(500);
            e.Property(x => x.Grade).HasMaxLength(30);
            e.Property(x => x.Scale).HasMaxLength(30);
            e.Property(x => x.ProductStatus).HasMaxLength(20);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.SalePrice).HasPrecision(18, 2);
            e.Property(x => x.OldPrice).HasPrecision(18, 2);
            e.Property(x => x.Rating).HasPrecision(3, 2);
            e.Property(x => x.PrimaryImageUrl).HasMaxLength(255);
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Slug);
            e.HasIndex(x => x.CategoryId);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<CatalogVariant>(e =>
        {
            e.ToTable("CatalogVariants");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Edition).HasMaxLength(60);
            e.Property(x => x.Color).HasMaxLength(60);
            e.Property(x => x.SKU).HasMaxLength(60).IsUnicode(false);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.SalePrice).HasPrecision(18, 2);
            e.Property(x => x.ImageUrl).HasMaxLength(255);
            e.HasOne(x => x.Product).WithMany(p => p.Variants)
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CatalogCategory>(e =>
        {
            e.ToTable("CatalogCategories");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Title).HasMaxLength(120);
            e.Property(x => x.Slug).HasMaxLength(120).IsUnicode(false);
        });

        builder.Entity<Wishlist>(e =>
        {
            e.HasKey(x => new { x.UserId, x.ProductId });
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.ProductId);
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
            e.Property(x => x.RequestId).HasMaxLength(64).IsUnicode(false);
            e.HasIndex(x => x.RequestId).IsUnique();   // SQL Server: EF tự thêm bộ lọc [RequestId] IS NOT NULL
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Coupon).WithMany(c => c.Orders)
                .HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Orders_Total", "[GrandTotal] = [Subtotal] + [ShippingFee] - [DiscountAmount]"));
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        // Giao dịch thanh toán trực tuyến (VNPay) — mỗi lần khách bấm thanh toán một dòng, TxnRef là mã gửi sang cổng.
        builder.Entity<PaymentTransaction>(e =>
        {
            e.Property(x => x.Provider).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.TxnRef).HasMaxLength(40).IsUnicode(false);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue(PaymentTransaction.StatusPending);
            e.Property(x => x.ResponseCode).HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.TransactionStatus).HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.ProviderTransactionNo).HasMaxLength(40).IsUnicode(false);
            e.Property(x => x.BankCode).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.HasIndex(x => x.TxnRef).IsUnique();
            e.HasIndex(x => x.OrderId);
            e.HasOne(x => x.Order).WithMany()
                .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => !x.Order.IsDeleted);   // đi cùng bộ lọc xóa mềm của Order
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
            e.HasIndex(x => x.ProductId);
            e.Property(x => x.VariantName).HasMaxLength(150);
            // Không đặt FK cho VariantId/ConsignmentItemId: biến thể có thể bị xóa sau khi bán, đơn vẫn giữ tên chụp lại.
            e.HasIndex(x => x.ConsignmentItemId);
        });

        builder.Entity<OrderStatusHistory>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(50);
            e.Property(x => x.Note).HasMaxLength(OrderStatusHistory.NoteMaxLength);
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
            e.HasIndex(x => x.ProductId);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "[Rating] >= 1 AND [Rating] <= 5"));
        });

        builder.Entity<ProductComment>(e =>
        {
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.AuthorName).HasMaxLength(100);
            e.Property(x => x.Content).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("Approved");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.HasIndex(x => new { x.ProductId, x.ParentId, x.CreatedAt });
            e.HasIndex(x => new { x.UserId, x.CreatedAt });   // đếm bình luận trong một giờ qua
            e.HasOne(x => x.Parent).WithMany(x => x.Replies).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AssistantUsage>(e =>
        {
            e.HasKey(x => new { x.Day, x.VisitorKey });
            e.Property(x => x.VisitorKey).HasMaxLength(460).IsUnicode(false);   // "u:" + mã tài khoản (tối đa 450)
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

        // Thư quảng cáo (đăng ký nhận tin có xác nhận, chiến dịch, nhật ký gửi từng người nhận).
        builder.Entity<NewsletterSubscriber>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue(NewsletterSubscriber.StatusPending);
            e.Property(x => x.Source).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.Token).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Token).IsUnique();
            e.HasIndex(x => x.Status);
            e.ToTable(t => t.HasCheckConstraint("CK_NewsletterSubscribers_Status", "[Status] IN ('Pending','Active','Unsubscribed')"));
        });

        builder.Entity<MailCampaign>(e =>
        {
            e.Property(x => x.Subject).HasMaxLength(200);
            e.Property(x => x.Eyebrow).HasMaxLength(60);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Intro).HasMaxLength(1000);
            e.Property(x => x.CouponCode).HasMaxLength(50);
            e.Property(x => x.CouponNote).HasMaxLength(200);
            e.Property(x => x.CtaText).HasMaxLength(60);
            e.Property(x => x.CtaUrl).HasMaxLength(500);
            e.Property(x => x.ProductIds).HasMaxLength(200).IsUnicode(false);
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue(MailCampaign.StatusDraft);
            e.Property(x => x.CreatedBy).HasMaxLength(450);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("sysutcdatetime()");
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => x.Status);
            e.ToTable(t => t.HasCheckConstraint("CK_MailCampaigns_Status", "[Status] IN ('Draft','Sending','Completed','Cancelled')"));
        });

        builder.Entity<MailCampaignRecipient>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(150);
            // Status là concurrency token: "giành" một dòng = UPDATE … WHERE Id = @id AND Status = 'Pending'.
            e.Property(x => x.Status).HasMaxLength(20).IsUnicode(false).IsConcurrencyToken().HasDefaultValue(MailCampaignRecipient.StatusPending);
            e.Property(x => x.Error).HasMaxLength(300);
            e.HasIndex(x => new { x.CampaignId, x.SubscriberId }).IsUnique();
            e.HasIndex(x => new { x.CampaignId, x.Status });
            e.HasIndex(x => new { x.SubscriberId, x.SentAt });
            e.HasIndex(x => x.SentAt);
            e.HasOne(x => x.Campaign).WithMany(c => c.Recipients).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Subscriber).WithMany().HasForeignKey(x => x.SubscriberId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_MailCampaignRecipients_Status", "[Status] IN ('Pending','Sending','Sent','Failed','Skipped')"));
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
