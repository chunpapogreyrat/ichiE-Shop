using IchiEShop.Mail;
using MimeKit;

namespace IchiEShop.Identity.Test.Services;

/// <summary>
/// Khung thư chung (<see cref="MailLayout"/>), mẫu thư giới thiệu sản phẩm, bản chữ thường, ảnh gắn trong thư.
/// </summary>
public class MailLayoutTests
{
    private static readonly MailOptions Options = new() { Hotline = "1900 1234", SiteUrl = "https://shop.ichie.test/", From = "ShopIChiE <shop@ichie.test>" };

    [Fact]
    public void Logo_CoSanTrongThuVien()
    {
        var logo = MailLayout.Logo;
        Assert.Equal(MailLayout.LogoCid, logo.ContentId);
        Assert.Equal("image/jpeg", logo.MediaType);
        Assert.InRange(logo.Data.Length, 1_000, 30_000);           // logo nhỏ, không làm thư nặng
        Assert.Equal(new byte[] { 0xFF, 0xD8 }, logo.Data[..2]);   // đúng là JPEG
    }

    [Fact]
    public void Page_CoLogo_DongXemTruoc_HoTro_VaChanThu()
    {
        var html = System.Net.WebUtility.HtmlDecode(MailLayout.Page(Options, "Tiêu đề", "Dòng xem trước", MailLayout.Section("<p>Nội dung</p>"), "Ghi chú chân thư"));

        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains($"cid:{MailLayout.LogoCid}", html);
        Assert.Contains("Dòng xem trước", html);
        Assert.Contains("Nội dung", html);
        Assert.Contains("Ghi chú chân thư", html);
        Assert.Contains("mailto:shop@ichie.test", html);           // email hỗ trợ mặc định = địa chỉ người gửi
        Assert.Contains("tel:19001234", html);
        Assert.Contains("https://shop.ichie.test/Products", html); // không bị "//" khi SiteUrl có dấu / cuối
    }

    [Fact]
    public void Page_KhongCoHotline_ThiKhongInDongGoi()
    {
        var html = MailLayout.Page(new MailOptions { Hotline = "", SupportEmail = "hotro@ichie.test" }, "T", "P", "", "F");
        Assert.DoesNotContain("tel:", html);
        Assert.Contains("mailto:hotro@ichie.test", html);
    }

    [Fact]
    public void MailText_BoPhanAn_GiuLienKet_GiaiMaKyTu()
    {
        var html = MailLayout.Page(Options, "T", "Xem trước bí mật", MailLayout.Section(
            "<p>Tổng &amp; phí</p>" + MailLayout.Button("Xem đơn", "https://shop.ichie.test/don?a=1&amp;b=2")), "F");

        var text = MailText.FromHtml(html);

        Assert.DoesNotContain("Xem trước bí mật", text);           // dòng xem trước ẩn không lặp lại trong bản chữ
        Assert.DoesNotContain("<", text);
        Assert.Contains("Tổng & phí", text);
        Assert.Contains("Xem đơn (https://shop.ichie.test/don?a=1&b=2)", text);
    }

    [Fact]
    public void SmtpMessage_CoBanChuThuong_BanHtml_VaAnhGanTrongThu()
    {
        var mail = new MailContent
        {
            To = "khach@ichie.test",
            Subject = "Thử",
            Html = """<p>Xin chào <img src="cid:ichie-logo"></p>""",
            Images = [MailLayout.Logo, MailLayout.Logo],             // trùng thì chỉ gắn một lần
        };

        var message = SmtpMailSender.BuildMessage(Options.From, mail);

        Assert.Equal("Xin chào", message.TextBody?.Trim());
        Assert.Contains("cid:ichie-logo", message.HtmlBody);
        var inline = Assert.Single(message.BodyParts.OfType<MimePart>(), p => p.ContentId is not null);
        Assert.Equal(MailLayout.LogoCid, inline.ContentId);
        Assert.Equal("image/jpeg", inline.ContentType.MimeType);
        Assert.Equal("ShopIChiE", ((MailboxAddress)message.From[0]).Name);
    }

    [Fact]
    public void SmtpMessage_ThuQuangCao_CoHeaderHuyDangKyMotCham()
    {
        var mail = new MailContent
        {
            To = "khach@ichie.test",
            Subject = "[QC] Hàng mới về",
            Html = "<p>Ưu đãi</p>",
            Headers = new Dictionary<string, string>
            {
                ["List-Unsubscribe"] = "<https://shop.ichie.test/Newsletter/OneClick?token=abc>",
                ["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click",
            },
        };

        var message = SmtpMailSender.BuildMessage(Options.From, mail);

        Assert.Equal("<https://shop.ichie.test/Newsletter/OneClick?token=abc>", message.Headers["List-Unsubscribe"]);
        Assert.Equal("List-Unsubscribe=One-Click", message.Headers["List-Unsubscribe-Post"]);
        Assert.Equal("[QC] Hàng mới về", message.Subject);
    }

    [Fact]
    public void PromoMail_GiuXuongDongCuaDoanGioiThieu_VaMaHoaNoiDung()
    {
        var html = PromoMailTemplate.Build(Options, new PromoMail { Title = "T", Intro = "Dòng 1\r\n<b>Dòng 2</b>" });

        Assert.Contains("<br>", html);
        Assert.DoesNotContain("<b>Dòng 2</b>", html);
    }

    [Fact]
    public void FilePreview_DoiCidThanhDataUri_ChenDongThongTinSauBody()
    {
        var html = MailLayout.Page(Options, "T", "P", "", "F");
        var preview = FileMailSender.ToPreviewHtml(new MailContent { To = "a@ichie.test", Subject = "S", Html = html, Images = [MailLayout.Logo] });

        Assert.DoesNotContain($"cid:{MailLayout.LogoCid}", preview);
        Assert.Contains("data:image/jpeg;base64,", preview);
        Assert.True(preview.IndexOf("Email giả lập", StringComparison.Ordinal) > preview.IndexOf("<body", StringComparison.Ordinal));
        Assert.Equal(1, preview.Split("<!DOCTYPE").Length - 1);   // không lồng hai trang HTML
    }

    [Theory]
    [InlineData("assets/images/products/a/1.jpg", null, null, "http://mvc:8080/assets/images/products/a/1.jpg")]
    [InlineData("/assets/x.jpg", null, null, "http://mvc:8080/assets/x.jpg")]
    [InlineData("http://localhost:5100/uploads/products/b.jpg", null, "http://gateway:8080", "http://gateway:8080/uploads/products/b.jpg")]
    [InlineData("https://cdn.ichie.test/c.jpg", null, "http://gateway:8080", "https://cdn.ichie.test/c.jpg")]
    [InlineData("assets/../../etc/passwd", null, null, null)]
    [InlineData("file:///etc/passwd", null, null, null)]
    public void FetchUrl_DoiSangDiaChiNoiBo(string url, string? _, string? uploadBase, string? expected)
    {
        var o = new MailOptions { SiteUrl = "https://shop.ichie.test", AssetBaseUrl = "http://mvc:8080/", UploadBaseUrl = uploadBase };
        Assert.Equal(expected, HttpMailImageSource.FetchUrl(o, url));
    }

    [Fact]
    public async Task KhongGanAnh_ThiDungDuongDanCongKhai()
    {
        var source = new HttpMailImageSource(
            Microsoft.Extensions.Options.Options.Create(new MailOptions { SiteUrl = "https://ichie.vn", EmbedImages = false }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<HttpMailImageSource>.Instance);

        var (src, image) = await source.GetAsync("assets/images/p/1.jpg", "sp1");

        Assert.Equal("https://ichie.vn/assets/images/p/1.jpg", src);
        Assert.Null(image);
    }

    [Fact]
    public void ThuGioiThieu_CoLuoiSanPham_GiaGach_PhanTramGiam_VaHuyNhanTin()
    {
        var html = PromoMailTemplate.Build(Options, new PromoMail
        {
            Eyebrow = "Sale cuối tuần",
            Title = "Gundam giảm đến 20%",
            Intro = "Chỉ 3 ngày <cuối tuần>",
            CouponCode = "ICHIE20",
            CouponNote = "Đơn từ 1.000.000đ",
            Products =
            [
                new PromoProduct("RX-78-2 Ver.Ka", 800_000m, "https://shop.ichie.test/p/1") { OldPrice = 1_000_000m, ImageSrc = "cid:sp1" },
                new PromoProduct("Figure Miku", 379_000m, "https://shop.ichie.test/p/2") { Badge = "Pre-order", Caption = "Good Smile" },
                new PromoProduct("Kamen Rider", 1_200_000m, "https://shop.ichie.test/p/3"),
            ],
            CtaText = "Xem tất cả ưu đãi",
            CtaUrl = "https://shop.ichie.test/Products",
            UnsubscribeUrl = "https://shop.ichie.test/unsub?t=abc",
        });

        Assert.Contains("RX-78-2 Ver.Ka", html);
        Assert.Contains("1.000.000đ", html);                       // giá gạch
        Assert.Contains("line-through", html);
        Assert.Contains("-20%", html);                             // tự tính phần trăm giảm
        Assert.Contains("Pre-order", html);
        Assert.Contains("ICHIE20", html);
        Assert.Contains("Kamen Rider", html);                      // số lẻ sản phẩm vẫn hiện đủ
        Assert.Contains("https://shop.ichie.test/unsub?t=abc", html);
        Assert.Contains("Hủy nhận tin", html);
        Assert.DoesNotContain("<cuối tuần>", html);                // chữ được mã hóa HTML
        Assert.Contains($"cid:{MailLayout.LogoCid}", html);
    }
}
