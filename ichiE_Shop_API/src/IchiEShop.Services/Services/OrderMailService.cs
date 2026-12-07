using System.Globalization;
using System.Net;
using System.Text;
using IchiEShop.Application.Common;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using IchiEShop.Infrastructure.Persistence;
using IchiEShop.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Services.Services;

/// <summary>
/// Soạn và gửi thư về đơn hàng: thư xác nhận khi khách vừa đặt, và thư báo khi đơn đổi trạng thái.
/// Chạy từ consumer (sự kiện <see cref="OrderMailRequested"/> qua outbox) nên không làm khách phải chờ máy chủ thư.
/// </summary>
public class OrderMailService
{
    /// <summary>Tiêu đề và câu mở đầu cho từng trạng thái đơn. Trạng thái không có trong đây thì KHÔNG gửi thư.</summary>
    private static readonly Dictionary<string, (string Subject, string Lead)> StatusMails = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Confirmed"] = ("Đơn hàng {0} đã được xác nhận", "Shop đã xác nhận đơn và đang chuẩn bị hàng."),
        ["Delivering"] = ("Đơn hàng {0} đang được giao", "Đơn đã bàn giao cho đơn vị vận chuyển, bạn chú ý điện thoại nhé."),
        ["Completed"] = ("Đơn hàng {0} đã giao thành công", "Cảm ơn bạn đã mua hàng tại ichiE Shop!"),
        ["Cancelled"] = ("Đơn hàng {0} đã được hủy", "Đơn hàng này đã được hủy. Nếu bạn đã thanh toán, shop sẽ liên hệ để hoàn tiền."),
    };

    private readonly IchiEShopDbContext _db;
    private readonly IMailSender _mail;
    private readonly ILogger<OrderMailService> _logger;

    public OrderMailService(IchiEShopDbContext db, IMailSender mail, ILogger<OrderMailService> logger)
    {
        _db = db;
        _mail = mail;
        _logger = logger;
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

        var (subject, lead) = request.Kind switch
        {
            OrderMailRequested.Placed =>
                ($"Đã nhận đơn hàng {order.OrderCode}", "Shop đã nhận đơn của bạn và sẽ xác nhận trong thời gian sớm nhất."),
            OrderMailRequested.PaymentReceived =>
                ($"Đã nhận thanh toán đơn {order.OrderCode}", $"Shop đã nhận được thanh toán qua {PaymentMethods.Label(order.PaymentMethod)}. Đơn sẽ sớm được đóng gói."),
            _ => StatusMails.TryGetValue(request.OrderStatus ?? string.Empty, out var m)
                ? (string.Format(m.Subject, order.OrderCode), m.Lead)
                : default
        };

        if (subject is null) return;   // trạng thái không cần báo cho khách (vd quay lại "Pending")

        await _mail.SendAsync(order.RecipientEmail!, $"ichiE Shop — {subject}", BuildBody(order, lead), ct);
        _logger.LogInformation("Đã gửi thư đơn {OrderCode} ({Kind}) tới {Email}.",
            order.OrderCode, request.Kind, order.RecipientEmail);
    }

    private static string Money(decimal value) => value.ToString("#,##0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";
    private static string E(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    private static string BuildBody(Order order, string lead)
    {
        var rows = new StringBuilder();
        foreach (var i in order.Items)
        {
            var name = E(i.ProductName);
            if (!string.IsNullOrWhiteSpace(i.VariantName)) name += $" <span style=\"color:#6b7280\">({E(i.VariantName)})</span>";
            rows.Append($"""
                <tr>
                  <td style="padding:8px 0;border-bottom:1px solid #eee">{name}</td>
                  <td style="padding:8px 0;border-bottom:1px solid #eee;text-align:center">{i.Quantity}</td>
                  <td style="padding:8px 0;border-bottom:1px solid #eee;text-align:right">{Money(i.UnitPrice * i.Quantity)}</td>
                </tr>
                """);
        }

        var discountRow = order.DiscountAmount > 0
            ? $"""<tr><td colspan="2" style="padding:4px 0">Giảm giá</td><td style="padding:4px 0;text-align:right">-{Money(order.DiscountAmount)}</td></tr>"""
            : string.Empty;

        return $"""
            <div style="font-family:Arial,Helvetica,sans-serif;max-width:600px;margin:0 auto;color:#111">
              <h2 style="color:#1d4ed8;margin:0 0 4px">ichiE Shop</h2>
              <p style="margin:0 0 16px;color:#6b7280">Mô hình Gundam, Figure, Tokusatsu chính hãng</p>
              <p>Chào {E(order.RecipientName)},</p>
              <p>{E(lead)}</p>
              <table style="width:100%;border-collapse:collapse;margin:16px 0">
                <thead>
                  <tr style="background:#f3f4f6">
                    <th style="padding:8px;text-align:left">Sản phẩm</th>
                    <th style="padding:8px;text-align:center">SL</th>
                    <th style="padding:8px;text-align:right">Thành tiền</th>
                  </tr>
                </thead>
                <tbody>{rows}</tbody>
                <tfoot>
                  <tr><td colspan="2" style="padding:4px 0">Tạm tính</td><td style="padding:4px 0;text-align:right">{Money(order.Subtotal)}</td></tr>
                  <tr><td colspan="2" style="padding:4px 0">Phí vận chuyển</td><td style="padding:4px 0;text-align:right">{Money(order.ShippingFee)}</td></tr>
                  {discountRow}
                  <tr><td colspan="2" style="padding:8px 0;font-weight:bold">Tổng cộng</td>
                      <td style="padding:8px 0;text-align:right;font-weight:bold;color:#1d4ed8">{Money(order.GrandTotal)}</td></tr>
                </tfoot>
              </table>
              <p style="margin:0 0 4px"><b>Mã đơn:</b> {E(order.OrderCode)}</p>
              <p style="margin:0 0 4px"><b>Người nhận:</b> {E(order.RecipientName)} — {E(order.RecipientPhone)}</p>
              <p style="margin:0 0 4px"><b>Địa chỉ:</b> {E(order.ShippingAddress)}{(string.IsNullOrWhiteSpace(order.Ward) ? "" : ", " + E(order.Ward))}{(string.IsNullOrWhiteSpace(order.Province) ? "" : ", " + E(order.Province))}</p>
              <p style="margin:0 0 16px"><b>Thanh toán:</b> {E(PaymentMethods.Label(order.PaymentMethod))}</p>
              <p style="color:#6b7280;font-size:13px">Tra cứu đơn bằng mã đơn và số điện thoại người nhận trên website.
                 Thư này được gửi tự động, bạn không cần trả lời.</p>
            </div>
            """;
    }
}
