using System.Globalization;
using System.Text;
using IchiEShop.Application.Common;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static IchiEShop.Mail.MailLayout;

namespace IchiEShop.Services.Services;

/// <summary>
/// Soạn và gửi thư về đơn hàng: thư xác nhận khi khách vừa đặt, thư báo đã nhận thanh toán và thư báo khi đơn đổi
/// trạng thái. Chạy từ consumer (sự kiện <see cref="OrderMailRequested"/> qua outbox) nên không làm khách phải chờ
/// máy chủ thư. Giao diện dùng khung chung <see cref="MailLayout"/>; ảnh sản phẩm được gắn thẳng vào thư.
/// </summary>
public class OrderMailService
{
    /// <summary>Nội dung theo từng loại thư. <see cref="Step"/>: bước trên thanh tiến trình, -1 = đơn đã hủy.</summary>
    private sealed record Kind(string Subject, string Pill, Tone Tone, string Title, string Lead, int Step);

    private static readonly string[] StepLabels = ["Đặt hàng", "Xác nhận", "Đang giao", "Hoàn tất"];

    /// <summary>Thư theo trạng thái đơn. Trạng thái không có trong đây thì KHÔNG gửi thư.</summary>
    private static readonly Dictionary<string, Kind> StatusMails = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Confirmed"] = new("Đơn hàng {0} đã được xác nhận", "Đã xác nhận", Tone.Blue,
            "Đơn hàng đã được xác nhận", "Shop đã xác nhận đơn và đang chuẩn bị hàng.", 1),
        ["Delivering"] = new("Đơn hàng {0} đang được giao", "Đang giao", Tone.Blue,
            "Đơn hàng đang trên đường tới bạn", "Đơn đã bàn giao cho đơn vị vận chuyển, bạn chú ý điện thoại nhé.", 2),
        ["Completed"] = new("Đơn hàng {0} đã giao thành công", "Hoàn tất", Tone.Green,
            "Giao hàng thành công!", "Cảm ơn bạn đã mua hàng tại ichiE Shop! Chúc bạn có những giờ lắp ráp và trưng bày thật vui.", 3),
        ["Cancelled"] = new("Đơn hàng {0} đã được hủy", "Đã hủy", Tone.Red,
            "Đơn hàng đã được hủy", "", -1),   // phần mở đầu tùy lý do hủy — xem CancelLead
    };

    /// <summary>Số ảnh sản phẩm tối đa gắn vào một thư (thư quá nặng dễ bị Gmail cắt hoặc coi là thư rác).</summary>
    public const int MaxImages = 8;

    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly TextInfo ViText = CultureInfo.GetCultureInfo("vi-VN").TextInfo;

    private readonly IchiEShopDbContext _db;
    private readonly IMailSender _mail;
    private readonly ILogger<OrderMailService> _logger;
    private readonly MailOptions _options;
    private readonly IMailImageSource? _images;
    private readonly UnpaidOrderPolicy? _unpaid;

    public OrderMailService(IchiEShopDbContext db, IMailSender mail, ILogger<OrderMailService> logger,
        IOptions<MailOptions>? options = null, IMailImageSource? images = null, UnpaidOrderPolicy? unpaid = null)
    {
        _unpaid = unpaid;
        _db = db;
        _mail = mail;
        _logger = logger;
        _options = options?.Value ?? new MailOptions();
        _images = images;
    }

    public async Task SendAsync(OrderMailRequested request, CancellationToken ct = default)
    {
        var order = await _db.Set<Order>().AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, ct);

        if (order is null)
        {
            _logger.LogWarning("Không tìm thấy đơn {OrderId} để gửi thư.", request.OrderId);
            return;
        }

        // Khách vãng lai có thể không để email — không có thì thôi, không coi là lỗi.
        if (string.IsNullOrWhiteSpace(order.RecipientEmail))
            return;

        var kind = KindOf(order, request.Kind, request.OrderStatus, request.CancelReason);
        if (kind is null) return;   // trạng thái không cần báo cho khách (vd quay lại "Pending")

        // Ảnh sản phẩm: tải song song, lỗi ảnh nào thì bỏ ảnh đó — thư vẫn gửi.
        var items = order.Items.OrderBy(i => i.Id).ToList();
        var srcs = new string?[items.Count];
        var images = new List<InlineImage> { Logo };
        if (_images is not null)
        {
            var loads = items.Take(MaxImages)
                .Select((item, i) => _images.GetAsync(item.ImageUrl, $"sp{i + 1}", ct))
                .ToList();
            var results = await Task.WhenAll(loads);
            for (var i = 0; i < results.Length; i++)
            {
                srcs[i] = results[i].Src;
                if (results[i].Image is { } img) images.Add(img);
            }
        }

        await _mail.SendAsync(new MailContent
        {
            To = order.RecipientEmail!,
            Subject = $"ichiE Shop — {string.Format(kind.Subject, order.OrderCode)}",
            Html = BuildBody(_options, order, items, srcs, kind, _unpaid?.PayBefore(order.PaymentMethod, order.PaymentStatus, order.OrderStatus, order.CreatedAt)),
            Images = images,
        }, ct);
        _logger.LogInformation("Đã gửi thư đơn {OrderCode} ({Kind}) tới {Email}.",
            order.OrderCode, request.Kind, order.RecipientEmail);
    }

    private static Kind? KindOf(Order order, string mailKind, string? status, string? cancelReason = null) => mailKind switch
    {
        OrderMailRequested.Placed => new Kind("Đã nhận đơn hàng {0}", "Đã nhận đơn", Tone.Orange,
            "Cảm ơn bạn đã đặt hàng!", "Shop đã nhận đơn của bạn và sẽ xác nhận trong thời gian sớm nhất.", 0),
        OrderMailRequested.PaymentReceived => new Kind("Đã nhận thanh toán đơn {0}", "Đã thanh toán", Tone.Green,
            "Shop đã nhận thanh toán",
            $"Shop đã nhận được thanh toán qua {PaymentMethods.Label(order.PaymentMethod)}." + (StepOf(order.OrderStatus) == 0 ? " Đơn sẽ sớm được đóng gói." : ""),
            StepOf(order.OrderStatus)),
        OrderMailRequested.Refunded => new Kind("Đã hoàn tiền đơn {0}", "Đã hoàn tiền", Tone.Green,
            "Shop đã hoàn tiền cho bạn",
            $"Shop đã hoàn {Money(order.GrandTotal)} của đơn đã hủy. Tùy ngân hàng, tiền có thể mất vài ngày mới hiện trong tài khoản của bạn.", -1),
        _ when string.Equals(status, PaymentStatuses.CancelledOrder, StringComparison.OrdinalIgnoreCase)
            => StatusMails[PaymentStatuses.CancelledOrder] with { Lead = CancelLead(order, cancelReason) },
        _ => StatusMails.GetValueOrDefault(status ?? string.Empty)
    };

    /// <summary>Vì sao đơn hủy + tiền của khách ra sao. Đã trả tiền thì nói rõ số shop sẽ hoàn, không nói "nếu đã thanh toán".</summary>
    private static string CancelLead(Order order, string? reason)
    {
        var why = reason switch
        {
            OrderMailRequested.OutOfStock => "Sản phẩm trong đơn vừa hết hàng nên shop đành phải hủy đơn. Shop xin lỗi vì sự bất tiện này.",
            OrderMailRequested.Unpaid => "Đơn chưa được thanh toán trong thời gian giữ hàng nên đã tự hủy. Nếu vẫn muốn mua, bạn đặt lại giúp shop nhé.",
            OrderMailRequested.CancelledByCustomer => "Đơn hàng này đã được hủy theo yêu cầu của bạn.",
            _ => "Đơn hàng này đã được hủy."
        };
        if (order.PaymentStatus == PaymentStatuses.Paid)
            return $"{why} Bạn đã thanh toán nên shop sẽ hoàn lại {Money(order.GrandTotal)} và báo bạn khi hoàn xong.";
        return string.Equals(order.PaymentMethod, PaymentMethods.Cod, StringComparison.OrdinalIgnoreCase)
            ? why
            : why + " Nếu bạn đã thanh toán, shop sẽ liên hệ để hoàn tiền.";
    }

    /// <summary>
    /// Dựng tiêu đề + HTML của thư mà không gửi — dùng để xem trước giao diện. <paramref name="imageSrcs"/> là
    /// <c>src</c> ảnh của từng dòng sản phẩm (theo thứ tự Id), null = ô trống. Trả null nếu loại thư này không gửi.
    /// </summary>
    public static (string Subject, string Html)? Render(MailOptions options, Order order, string mailKind, string? status = null,
        IReadOnlyList<string?>? imageSrcs = null, string? cancelReason = null)
    {
        var kind = KindOf(order, mailKind, status, cancelReason);
        if (kind is null) return null;
        var items = order.Items.OrderBy(i => i.Id).ToList();
        var srcs = Enumerable.Range(0, items.Count).Select(i => imageSrcs is not null && i < imageSrcs.Count ? imageSrcs[i] : null).ToList();
        return ($"ichiE Shop — {string.Format(kind.Subject, order.OrderCode)}", BuildBody(options, order, items, srcs, kind));
    }

    private static string LowerFirst(string text) =>
        text.Length == 0 ? text : char.ToLower(text[0], CultureInfo.GetCultureInfo("vi-VN")) + text[1..];

    /// <summary>Tên ngắn của cách thanh toán cho ô thông tin (nhãn đầy đủ quá dài cho ô hẹp).</summary>
    private static string ShortPayment(string? method) => method?.Trim().ToUpperInvariant() switch
    {
        "COD" => "COD",
        "VNPAY" => "VNPay",
        "MOMO" => "MoMo",
        "ZALOPAY" => "ZaloPay",
        "BANK" => "Chuyển khoản",
        _ => PaymentMethods.Label(method),
    };

    private static int StepOf(string? status) => status?.ToLowerInvariant() switch
    {
        "confirmed" => 1,
        "delivering" => 2,
        "completed" => 3,
        _ => 0,
    };

    private static string BuildBody(MailOptions o, Order order, IReadOnlyList<OrderItem> items, IReadOnlyList<string?> srcs, Kind kind, DateTime? payBefore = null)
    {
        var name = ViText.ToTitleCase(order.RecipientName.Trim().ToLower(CultureInfo.GetCultureInfo("vi-VN")));
        var rows = new StringBuilder();

        rows.Append(Hero(Pill(kind.Pill, kind.Tone), kind.Title, $"Chào <b style=\"color:{Ink}\">{E(name)}</b>, {E(LowerFirst(kind.Lead))}"));

        rows.Append(kind.Step >= 0
            ? Section(Steps(StepLabels, kind.Step), 22)
            : order.PaymentStatus == PaymentStatuses.Refunded
            ? Section(Notice("Bạn chưa nhận được tiền sau vài ngày? Trả lời thư này để shop kiểm tra giúp bạn.", Tone.Blue), 20)
            : Section(Notice($"<b>Đơn {E(order.OrderCode)} đã hủy.</b> Nếu đây là nhầm lẫn, bạn có thể đặt lại bất cứ lúc nào hoặc trả lời thư này để shop hỗ trợ.", Tone.Red), 20));

        var placedAt = (order.CreatedAt == default ? DateTime.UtcNow : order.CreatedAt).Add(VietnamOffset);
        var paid = string.Equals(order.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase);
        var cod = string.Equals(order.PaymentMethod, PaymentMethods.Cod, StringComparison.OrdinalIgnoreCase);
        var payState = PaymentStatuses.NeedsRefund(order.OrderStatus, order.PaymentStatus)
            ? $"""<span style="color:#A85F00">Chờ hoàn tiền</span>"""
            : order.PaymentStatus == PaymentStatuses.Refunded
            ? $"""<span style="color:{Green}">Đã hoàn tiền</span>"""
            : paid
            ? $"""<span style="color:{Green}">Đã thanh toán</span>"""
            : cod ? $"""<span style="color:{Muted};font-weight:600">Trả khi nhận hàng</span>"""
                  : $"""<span style="color:#A85F00">Chờ thanh toán</span>""";
        rows.Append(Section(InfoGrid(
            ("Mã đơn", $"""<span style="color:{Blue}">{E(order.OrderCode)}</span>"""),
            ("Ngày đặt", placedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)),
            ("Thanh toán", $"{E(ShortPayment(order.PaymentMethod))}<br>{payState}")), 22));

        // Sản phẩm
        var list = new StringBuilder(Label($"Sản phẩm ({items.Sum(i => i.Quantity)})"));
        for (var i = 0; i < items.Count; i++)
        {
            var it = items[i];
            var detail = new List<string>();
            if (!string.IsNullOrWhiteSpace(it.VariantName)) detail.Add(E(it.VariantName));
            detail.Add($"SL {it.Quantity} × {Money(it.UnitPrice)}");
            list.Append(ProductRow(srcs[i], it.ProductName, string.Join(" · ", detail), Money(it.UnitPrice * it.Quantity), i == items.Count - 1));
        }
        rows.Append(Section(list.ToString(), 26));

        var lines = new List<(string, string)>
        {
            ("Tạm tính", Money(order.Subtotal)),
            ("Phí vận chuyển", order.ShippingFee > 0 ? Money(order.ShippingFee) : "Miễn phí"),
        };
        if (order.DiscountAmount > 0) lines.Add(("Giảm giá", "-" + Money(order.DiscountAmount)));
        rows.Append(Section(Totals(lines, "Tổng cộng", Money(order.GrandTotal)), 8));

        // Giao hàng
        var address = string.Join(", ", new[] { order.ShippingAddress, order.Ward, order.District, order.Province }
            .Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));
        var ship = new List<(string, string)>
        {
            ("Người nhận", $"<b>{E(name)}</b> — {E(order.RecipientPhone)}"),
            ("Địa chỉ", E(address)),
        };
        if (!string.IsNullOrWhiteSpace(order.ShippingMethod)) ship.Add(("Vận chuyển", E(order.ShippingMethod)));
        if (!string.IsNullOrWhiteSpace(order.Note)) ship.Add(("Ghi chú", E(order.Note)));
        rows.Append(Section(Label("Giao hàng") + Details(ship), 26));

        if (!paid && !cod && kind.Step >= 0 && kind.Step < 3)
        {
            // Khách vãng lai không mở được trang chi tiết đơn (cần đăng nhập) → nhờ shop gửi lại liên kết thanh toán.
            var how = order.UserId is not null
                ? "Nếu chưa thanh toán xong, mở chi tiết đơn để thanh toán lại."
                : "Nếu chưa thanh toán xong, trả lời thư này để shop gửi lại liên kết thanh toán.";
            if (payBefore is DateTime due)
                how += $" Shop giữ hàng đến <b>{due.Add(VietnamOffset).ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture)}</b>, sau đó đơn tự hủy.";
            rows.Append(Section(Notice($"Đơn đang <b>chờ thanh toán qua {E(PaymentMethods.Label(order.PaymentMethod))}</b>. {how}", Tone.Orange), 20));
        }

        // Nút: thành viên mở được trang đơn; khách vãng lai tra đơn bằng mã + SĐT ở mục "Theo dõi đơn hàng".
        if (order.UserId is not null)
            rows.Append(Section(Button("Xem chi tiết đơn hàng", Url(o, $"Account/OrderDetail?code={Uri.EscapeDataString(order.OrderCode)}")), 26));
        else
        {
            rows.Append(Section(Button("Tiếp tục mua sắm", Url(o, "Products")), 26));
            rows.Append(Section($"""<p style="margin:12px 0 0;text-align:center;font-size:13px;line-height:20px;color:{Muted}">Tra cứu đơn: trên website, mở nút hỗ trợ ở góc phải → <b>Theo dõi đơn hàng</b>, nhập mã <b>{E(order.OrderCode)}</b> và số điện thoại nhận hàng.</p>"""));
        }

        var preheader = $"{kind.Lead} Mã đơn {order.OrderCode} · Tổng {Money(order.GrandTotal)}";
        var footer = $"Thư gửi tới {E(order.RecipientEmail)} vì bạn đã đặt hàng tại ichiE Shop.";
        return Page(o, string.Format(kind.Subject, order.OrderCode), preheader, rows.ToString(), footer);
    }
}
