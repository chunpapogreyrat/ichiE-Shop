using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Mail;
using IchiEShop.Services.Services;
using IchiEShop.Test.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;

namespace IchiEShop.Test.Services;

/// <summary>
/// Thư về đơn hàng: thư xác nhận khi khách vừa đặt và thư báo khi đơn đổi trạng thái.
/// Gửi qua consumer (sự kiện trong outbox) nên khách không phải chờ máy chủ thư.
/// </summary>
public class OrderMailServiceTests
{
    /// <summary>Ghi lại thư thay vì gửi thật.</summary>
    private sealed class RecordingMail : IMailSender
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = new();
        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
        {
            Sent.Add((to, subject, htmlBody));
            return Task.CompletedTask;
        }
    }

    private static (TestDbContext Ctx, OrderMailService Svc, RecordingMail Mail) Setup()
    {
        var (ctx, _) = TestUnitOfWork.Create();
        var mail = new RecordingMail();
        return (ctx, new OrderMailService(ctx, mail, NullLogger<OrderMailService>.Instance), mail);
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
        Assert.Contains("&lt;script&gt;", body);
    }
}
