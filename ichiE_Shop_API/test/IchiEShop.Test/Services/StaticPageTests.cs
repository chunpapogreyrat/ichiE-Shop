using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Entity.Models;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;

namespace IchiEShop.Test.Services;

/// <summary>Trang tĩnh (CNPM FR-12): định dạng nội dung an toàn + quản lý trang.</summary>
public class StaticPageTests
{
    private static SaveStaticPageDto Dto(string slug = "chinh-sach-doi-tra", bool published = true) => new()
    {
        Title = " Chính sách đổi trả ", Slug = slug, Summary = "  ", Content = "## Điều kiện\n- 7 ngày",
        IsPublished = published, ShowInFooter = true, Position = 2
    };

    [Fact]
    public void Content_EncodesHtml_ThenAppliesFormatting()
    {
        var html = PageContent.ToHtml("Xin chào <script>alert(1)</script>\ndòng 2\n\n## Mục **A**\n- một\n- <b>hai</b>\n\nĐoạn **đậm** cuối");

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.Contains("<p>Xin chào &lt;script&gt;alert(1)&lt;/script&gt;<br>dòng 2</p>", html);
        Assert.Contains("<h3 id=\"muc-1\">Mục <strong>A</strong></h3>", html);
        Assert.Contains("<ul>\n<li>một</li>\n<li>&lt;b&gt;hai&lt;/b&gt;</li>\n</ul>", html);
        Assert.Contains("<p>Đoạn <strong>đậm</strong> cuối</p>", html);
    }

    [Fact]
    public void Content_HeadingsForTableOfContents_InOrder()
    {
        var headings = PageContent.Headings("## Một\nđoạn\n\n## Hai\n\n- x");
        Assert.Equal(new[] { ("muc-1", "Một"), ("muc-2", "Hai") }, headings.Select(h => (h.Id, h.Text)));
        Assert.Empty(PageContent.Headings(null));
        Assert.Equal(string.Empty, PageContent.ToHtml("   "));
    }

    [Fact]
    public async Task Create_TrimsAndRecordsActor_DuplicateSlugRejected()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new StaticPageService(uow);

        var created = await svc.CreateAsync(Dto(), "Admin ichiE (Admin)");
        Assert.Equal("Chính sách đổi trả", created.Title);
        Assert.Null(created.Summary);
        Assert.Equal("Admin ichiE (Admin)", created.UpdatedBy);

        await Assert.ThrowsAsync<BusinessException>(() => svc.CreateAsync(Dto("chinh-sach-doi-tra"), "A"));
        var other = await svc.CreateAsync(Dto("huong-dan"), "A");
        await Assert.ThrowsAsync<BusinessException>(() => svc.UpdateAsync(other.Id, Dto("chinh-sach-doi-tra"), "A"));
        Assert.Equal(2, ctx.Set<StaticPage>().Count());
    }

    [Fact]
    public async Task Public_OnlyPublished_ListHasNoContent()
    {
        var (_, uow) = TestUnitOfWork.Create();
        var svc = new StaticPageService(uow);
        await svc.CreateAsync(Dto("dang-bat"), "A");
        var hidden = await svc.CreateAsync(Dto("dang-tat", published: false), "A");

        var list = await svc.GetPublishedAsync();
        Assert.Equal("dang-bat", Assert.Single(list).Slug);
        Assert.Equal(string.Empty, list[0].Content);          // danh sách chân trang không kéo theo nội dung dài

        Assert.NotNull(await svc.GetPublishedBySlugAsync("DANG-BAT"));
        Assert.Null(await svc.GetPublishedBySlugAsync("dang-tat"));
        Assert.Equal(2, (await svc.GetAllAsync()).Count);       // quản trị thấy cả trang tắt
        Assert.NotEmpty((await svc.GetByIdAsync(hidden.Id))!.Content);
    }

    [Fact]
    public async Task Update_SetsUpdatedAt_Delete_RemovesPage()
    {
        var (ctx, uow) = TestUnitOfWork.Create();
        var svc = new StaticPageService(uow);
        var p = await svc.CreateAsync(Dto(), "A");

        var updated = await svc.UpdateAsync(p.Id, Dto(published: false), "Staff B (Staff)");
        Assert.False(updated!.IsPublished);
        Assert.NotNull(updated.UpdatedAt);
        Assert.Equal("Staff B (Staff)", updated.UpdatedBy);
        Assert.Null(await svc.UpdateAsync(9999, Dto(), "A"));

        Assert.True(await svc.DeleteAsync(p.Id));
        Assert.False(await svc.DeleteAsync(p.Id));
        Assert.Empty(ctx.Set<StaticPage>());
    }
}
