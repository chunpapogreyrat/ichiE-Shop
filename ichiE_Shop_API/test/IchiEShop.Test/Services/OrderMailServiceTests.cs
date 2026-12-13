using IchiEShop.Application.Common;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Mail;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace IchiEShop.Test.Services;

/// <summary>
/// Thư về đơn hàng: thư xác nhận khi khách vừa đặt và thư báo khi đơn đổi trạng thái.
/// Gửi qua consumer (sự kiện trong outbox) nên khách không phải chờ máy chủ thư.
/// </summary>
public class OrderMailServiceTests
{
    private static (TestDbContext Ctx, OrderMailService Svc, RecordingMail Mail) Setup(IMailImageSource? images = null)
    {
        var (ctx, _) = TestUnitOfWork.Create();
        var mail = new RecordingMail();
        var options = Options.Create(new MailOptions { SiteUrl = "https://shop.ichie.test" });
        return (ctx, new OrderMailService(ctx, mail, NullLogger<OrderMailService>.Instance, options, images), mail);
    }

    private static Order SeedOrder(TestDbContext ctx, string? email = "khach@ichie.test", string status = "Pending")
    {
        var order = new Order
        {
            OrderCode = "ICE" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            RecipientName = "Nguyễn Văn Khách",
            RecipientPhone = "0909000111",
            RecipientEmail = email,
            ShippingAddress = "1 Đường Thử",
            Ward = "Phường 1",
            Province = "TP. Hồ Chí Minh",
            Subtotal = 250_000m,
            ShippingFee = 30_000m,
            DiscountAmount = 20_000m,
            GrandTotal = 260_000m,
            PaymentMethod = "COD",
            PaymentStatus = "Unpaid",
            OrderStatus = status,
            CreatedAt = DateTime.UtcNow,
            RowVersion = new byte[8],
            Items =
            {
                new OrderItem { ProductId = 1, ProductName = "Gundam RX-78", VariantName = "Bản giới hạn", Quantity = 2, UnitPrice = 125_000m },
            },
        };
        ctx.Set<Order>().Add(order);
        ctx.SaveChanges();
        return order;
    }

    [Fact]
    public async Task DonVuaDat_ThiGuiThuXacNhan()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx);

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });

        var thu = Assert.Single(mail.Sent);
        Assert.Equal("khach@ichie.test", thu.To);
        Assert.Contains(order.OrderCode, thu.Subject);
        Assert.Contains("Đã nhận đơn hàng", thu.Subject);
        // Nội dung phải có đủ thông tin khách cần
        Assert.Contains("Gundam RX-78", thu.Body);
        Assert.Contains("Bản giới hạn", thu.Body);
        Assert.Contains("260.000đ", thu.Body);          // tổng cộng, định dạng tiền Việt
        Assert.Contains("-20.000đ", thu.Body);          // dòng giảm giá
        Assert.Contains(order.RecipientPhone, thu.Body);
        Assert.Contains("COD", thu.Body);
    }

    [Theory]
    [InlineData("Confirmed", "đã được xác nhận")]
    [InlineData("Delivering", "đang được giao")]
    [InlineData("Completed", "đã giao thành công")]
    [InlineData("Cancelled", "đã được hủy")]
    public async Task DoiTrangThai_ThiGuiThuBao(string status, string trongTieuDe)
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx);

        await svc.SendAsync(new OrderMailRequested
        {
            OrderId = order.Id, Kind = OrderMailRequested.StatusChanged, OrderStatus = status
        });

        Assert.Contains(trongTieuDe, Assert.Single(mail.Sent).Subject);
    }

    [Fact]
    public async Task TrangThaiKhongCanBao_ThiKhongGuiThu()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx);

        await svc.SendAsync(new OrderMailRequested
        {
            OrderId = order.Id, Kind = OrderMailRequested.StatusChanged, OrderStatus = "Pending"
        });

        Assert.Empty(mail.Sent);
    }

    [Fact]
    public async Task KhachKhongDeEmail_ThiBoQua_KhongLoi()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx, email: null);

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });
        await svc.SendAsync(new OrderMailRequested { OrderId = SeedOrder(ctx, email: "  ").Id, Kind = OrderMailRequested.Placed });

        Assert.Empty(mail.Sent);
    }

    [Fact]
    public async Task DonKhongTonTai_ThiBoQua_KhongLoi()
    {
        var (_, svc, mail) = Setup();
        await svc.SendAsync(new OrderMailRequested { OrderId = 999999, Kind = OrderMailRequested.Placed });
        Assert.Empty(mail.Sent);
    }

    [Fact]
    public async Task TenKhachCoKyTuDacBiet_ThiKhongVoHtml()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx);
        order.RecipientName = "<script>alert(1)</script>";
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });

        var body = Assert.Single(mail.Sent).Body;
        Assert.DoesNotContain("<script>alert(1)</script>", body);   // đã được mã hóa, không chạy được
        Assert.Contains("&lt;script&gt;", body, StringComparison.OrdinalIgnoreCase);   // tên được viết hoa chữ đầu nhưng vẫn mã hóa
    }

    // ───────────────────────── Giao diện thư mới (khung chung, ảnh, nút) ─────────────────────────

    [Fact]
    public async Task ThuDonHang_GanLogoVaAnhSanPham_AnhLoiThiBoQua()
    {
        var images = new FakeImages();
        var (ctx, svc, mail) = Setup(images);
        var order = SeedOrder(ctx);
        order.Items.First().ImageUrl = "assets/images/products/gundam/1.jpg";
        order.Items.Add(new OrderItem { ProductId = 2, ProductName = "Figure lỗi ảnh", ImageUrl = "http://nowhere/x.jpg", Quantity = 1, UnitPrice = 10_000m });
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });

        var thu = Assert.Single(mail.Full);
        Assert.Contains(thu.Images, i => i.ContentId == MailLayout.LogoCid);   // logo luôn có
        Assert.Contains(thu.Images, i => i.ContentId == "sp1");                // ảnh sản phẩm tải được
        Assert.Equal(2, thu.Images.Count);                                     // ảnh lỗi bị bỏ, thư vẫn gửi
        Assert.Contains("cid:sp1", thu.Html);
        Assert.Contains("Figure lỗi ảnh", thu.Html);
        Assert.Equal(2, images.Asked.Count);
    }

    [Fact]
    public async Task ThuDonHang_KhongCoNguonAnh_VanGuiDuNoiDung()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx);
        order.Items.First().ImageUrl = "assets/images/products/gundam/1.jpg";
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });

        var thu = Assert.Single(mail.Full);
        Assert.Equal([MailLayout.LogoCid], thu.Images.Select(i => i.ContentId));
        Assert.DoesNotContain("cid:sp1", thu.Html);
    }

    [Fact]
    public async Task ThanhVien_CoNutXemDon_KhachVangLai_HuongDanTraCuu()
    {
        var (ctx, svc, mail) = Setup();
        var member = SeedOrder(ctx);
        member.UserId = "user-1";
        var guest = SeedOrder(ctx);
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = member.Id, Kind = OrderMailRequested.Placed });
        await svc.SendAsync(new OrderMailRequested { OrderId = guest.Id, Kind = OrderMailRequested.Placed });

        Assert.Contains($"https://shop.ichie.test/Account/OrderDetail?code={member.OrderCode}", mail.Sent[0].Body);
        Assert.DoesNotContain("Account/OrderDetail", mail.Sent[1].Body);
        Assert.Contains("Theo dõi đơn hàng", mail.Sent[1].Body);
        Assert.Contains(guest.OrderCode, mail.Sent[1].Body);
    }

    [Fact]
    public async Task DonHuy_HienThongBaoHuy_KhongHienThanhTienTrinh()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx, status: "Cancelled");

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.StatusChanged, OrderStatus = "Cancelled" });

        var body = Assert.Single(mail.Sent).Body;
        Assert.Contains("đã hủy", body);
        Assert.DoesNotContain("Đang giao", body);          // không có nhãn của thanh tiến trình
    }

    [Fact]
    public async Task DonChuyenKhoanChuaTra_NhacThanhToan_DonCod_KhongNhac()
    {
        var (ctx, svc, mail) = Setup();
        var vnpay = SeedOrder(ctx);
        vnpay.PaymentMethod = "VNPAY";
        var cod = SeedOrder(ctx);
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = vnpay.Id, Kind = OrderMailRequested.Placed });
        await svc.SendAsync(new OrderMailRequested { OrderId = cod.Id, Kind = OrderMailRequested.Placed });

        Assert.Contains("chờ thanh toán", mail.Sent[0].Body);
        Assert.DoesNotContain("chờ thanh toán", mail.Sent[1].Body);
        Assert.Contains("Trả khi nhận hàng", mail.Sent[1].Body);
    }

    [Fact]
    public async Task TenSanPhamCoKyTuDacBiet_ThiKhongVoHtml()
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx);
        order.Items.First().ProductName = "<img src=x onerror=alert(1)>";
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });

        Assert.DoesNotContain("<img src=x", Assert.Single(mail.Sent).Body);
    }

    [Theory]
    [InlineData(null, "Unpaid", "COD", "đơn hàng này đã được hủy")]
    [InlineData(OrderMailRequested.OutOfStock, "Unpaid", "COD", "vừa hết hàng")]
    [InlineData(OrderMailRequested.Unpaid, "Unpaid", "VNPAY", "chưa được thanh toán trong thời gian giữ hàng")]
    [InlineData(OrderMailRequested.CancelledByCustomer, "Unpaid", "COD", "theo yêu cầu của bạn")]
    [InlineData(OrderMailRequested.OutOfStock, "Paid", "VNPAY", "shop sẽ hoàn lại 260.000đ")]
    public async Task DonBiHuy_ThuNoiDungLyDo(string? reason, string payment, string method, string mongDoi)
    {
        var (ctx, svc, mail) = Setup();
        var order = SeedOrder(ctx, status: "Cancelled");
        (order.PaymentStatus, order.PaymentMethod) = (payment, method);
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested
        {
            OrderId = order.Id, Kind = OrderMailRequested.StatusChanged, OrderStatus = "Cancelled", CancelReason = reason
        });

        Assert.Contains(mongDoi, System.Net.WebUtility.HtmlDecode(Assert.Single(mail.Sent).Body));
    }

    [Fact]
    public async Task DonTraTruoc_ThuGhiHanThanhToan()
    {
        var (ctx, _, mail) = Setup();
        var policy = new UnpaidOrderPolicy(new OrderOptions { UnpaidExpireHours = 24 }, new SePayOptions());
        var svc = new OrderMailService(ctx, mail, NullLogger<OrderMailService>.Instance, unpaid: policy);
        var order = SeedOrder(ctx);
        order.PaymentMethod = "VNPAY";
        order.CreatedAt = new DateTime(2026, 12, 13, 8, 30, 0, DateTimeKind.Utc);
        ctx.SaveChanges();

        await svc.SendAsync(new OrderMailRequested { OrderId = order.Id, Kind = OrderMailRequested.Placed });

        Assert.Contains("Shop giữ hàng đến <b>15:30 14/12/2026</b>", Assert.Single(mail.Sent).Body);   // giờ Việt Nam
    }
}
