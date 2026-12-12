using System.Net;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Mail;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using IchiEShop.UserDirectory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>Thư báo khách khi shop trả lời bình luận sản phẩm (chạy từ consumer của sự kiện CommentReplyMailRequested).</summary>
public class CommentReplyMailServiceTests
{
    private sealed record Env(TestDbContext Db, CommentReplyMailService Svc, RecordingMail Mail, ProductComment Question, ProductComment Reply, int ProductId)
    {
        public Task SendAsync() => Svc.SendAsync(new CommentReplyMailRequested { ReplyId = Reply.Id, QuestionId = Question.Id });
        public ProductComment Comment(int id) => Db.Set<ProductComment>().Single(c => c.Id == id);
        public UserAccount Customer => Db.Set<UserAccount>().Single();
    }

    private static Env Setup(string question = "Có kèm giá đỡ không shop?", string reply = "Có kèm bạn nhé.", string product = "Wing Gundam", string? fullName = "Nguyễn Văn Khách")
    {
        var (ctx, _) = TestUnitOfWork.Create();
        var p = new CatalogProduct
        {
            Id = TestIds.Next(), Name = product, Slug = "p", SKU = "S", CategoryId = 1, Price = 1000m, RowVersion = new byte[8],
            PrimaryImageUrl = "assets/images/products/gundam/1.jpg"
        };
        ctx.Set<CatalogProduct>().Add(p);
        ctx.Set<UserAccount>().Add(new UserAccount { Id = "khach", UserName = "khach", Email = "khach@ichie.test", FullName = fullName, CreatedAt = DateTime.UtcNow });
        var q = new ProductComment
        {
            ProductId = p.Id, UserId = "khach", AuthorName = "Nguyễn Văn Khách", Content = question,
            CreatedAt = new DateTime(2026, 12, 12, 18, 30, 0, DateTimeKind.Utc)
        };
        ctx.Set<ProductComment>().Add(q);
        ctx.SaveChanges();
        var a = new ProductComment { ProductId = p.Id, ParentId = q.Id, UserId = "admin", AuthorName = "ichiE Shop", Content = reply, IsShop = true, CreatedAt = DateTime.UtcNow };
        ctx.Set<ProductComment>().Add(a);
        ctx.SaveChanges();

        var mail = new RecordingMail();
        var options = Options.Create(new MailOptions { SiteUrl = "https://shop.ichie.test" });
        return new Env(ctx, new CommentReplyMailService(ctx, mail, NullLogger<CommentReplyMailService>.Instance, options, new FakeImages()), mail, q, a, p.Id);
    }

    [Fact]
    public async Task Mail_HasQuestion_Answer_Product_AndLinkToThread()
    {
        var env = Setup();
        await env.SendAsync();

        var mail = Assert.Single(env.Mail.Full);
        Assert.Equal("khach@ichie.test", mail.To);
        Assert.Equal("ichiE Shop — Đã trả lời bình luận của bạn: Wing Gundam", mail.Subject);
        Assert.Equal([MailLayout.LogoCid, "sp1"], mail.Images.Select(i => i.ContentId));
        Assert.Contains($"href=\"https://shop.ichie.test/Products/Detail?id={env.ProductId}#binh-luan-{env.Question.Id}\"", mail.Html);

        var text = MailText.FromHtml(mail.Html);
        Assert.Contains("Nguyễn Văn Khách", text);
        Assert.Contains("Có kèm giá đỡ không shop?", text);
        Assert.Contains("Có kèm bạn nhé.", text);
        Assert.Contains("01:30 ngày 13/12/2026", text);   // giờ Việt Nam
    }

    [Fact]
    public async Task Mail_EncodesUserText_KeepsLineBreaks_ShortensLongProductName()
    {
        var env = Setup("<script>alert(1)</script>", "Dòng một\r\nDòng hai\n<b>ba</b>", string.Join(' ', Enumerable.Repeat("Gundam", 20)), fullName: null);
        await env.SendAsync();

        var mail = Assert.Single(env.Mail.Full);
        Assert.DoesNotContain("<script>alert", mail.Html);
        Assert.DoesNotContain("<b>ba</b>", mail.Html);
        Assert.Contains("Dòng một<br>Dòng hai<br><b>ba</b>", WebUtility.HtmlDecode(mail.Html));
        Assert.Contains("Chào bạn", WebUtility.HtmlDecode(mail.Html));
        Assert.EndsWith("Gundam…", mail.Subject);
        Assert.InRange(mail.Subject.Length, 60, 110);
    }

    public static TheoryData<string> Obsolete => new() { "reply hidden", "thread hidden", "reply deleted", "question deleted", "account locked", "no email", "product deleted" };

    /// <summary>Đổi ý trong lúc thư còn chờ gửi: shop ẩn câu trả lời, khách xóa câu hỏi, tài khoản bị khóa… → không gửi, không lỗi.</summary>
    [Theory]
    [MemberData(nameof(Obsolete))]
    public async Task NoMail_WhenThingsChangedBeforeSending(string change)
    {
        var env = Setup();
        switch (change)
        {
            case "reply hidden": env.Comment(env.Reply.Id).Status = "Hidden"; break;
            case "thread hidden": env.Comment(env.Question.Id).Status = "Hidden"; break;
            case "reply deleted": env.Db.Remove(env.Comment(env.Reply.Id)); break;
            case "question deleted": env.Db.RemoveRange(env.Db.Set<ProductComment>()); break;
            case "account locked": env.Customer.Status = "Locked"; break;
            case "no email": env.Customer.Email = " "; break;
            case "product deleted": env.Db.Set<CatalogProduct>().Single().IsDeleted = true; break;
        }
        env.Db.SaveChanges();

        await env.SendAsync();
        Assert.Empty(env.Mail.Full);
    }
}
