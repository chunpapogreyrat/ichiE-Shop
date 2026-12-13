using System.Net;
using System.Net.Sockets;
using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;
using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Contracts.Notifications;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Thanh toán qua cổng VNPay (chuẩn 2.1.0, môi trường thử). Luồng:
/// <list type="number">
/// <item>Khách bấm thanh toán → <see cref="CreatePaymentUrlAsync"/> ghi một <see cref="PaymentTransaction"/> "Pending" và trả đường
/// dẫn đã ký sang trang VNPay.</item>
/// <item>VNPay gọi IPN (máy chủ tới máy chủ) và đưa khách quay về trang của shop — cả hai mang cùng bộ tham số có chữ ký;
/// <see cref="HandleCallbackAsync"/> kiểm chữ ký, mã website, số tiền rồi mới đánh dấu đơn đã thanh toán. Chạy máy cá nhân
/// (VNPay không gọi được IPN vào localhost) thì trang quay về vẫn xác nhận được vì dữ liệu đã được VNPay ký.</item>
/// </list>
/// </summary>
public class VnPayService : IVnPayService
{
    public const string Provider = "VNPAY";
    public const string GatewayActor = "Cổng VNPay";
    private const string PaidLabel = "Đã xác nhận thanh toán";
    private const string FailedLabel = "Thanh toán VNPay không thành công";
    private static readonly System.Globalization.CultureInfo ViCulture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    private readonly IUnitOfWork _uow;
    private readonly IIntegrationEvents _events;
    private readonly VnPayOptions _options;
    private readonly ILogger<VnPayService> _logger;

    public VnPayService(IUnitOfWork uow, IIntegrationEvents events, IOptions<VnPayOptions> options, ILogger<VnPayService> logger)
    {
        _uow = uow;
        _events = events;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<VnPayPaymentUrlDto?> CreatePaymentUrlAsync(string orderCode, OrderViewer viewer, string? clientIp)
    {
        var order = await _uow.Repository<Order>().Entities.FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order is null || !OrderService.CanView(order, viewer)) return null;

        if (!string.Equals(order.PaymentMethod, Provider, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Đơn này không chọn thanh toán qua VNPay.");
        if (order.OrderStatus == "Cancelled")
            throw new BusinessException("Đơn đã hủy, không thể thanh toán.");
        if (order.PaymentStatus == "Paid")
            throw new BusinessException("Đơn này đã được thanh toán.");
        if (!_options.IsConfigured)
            throw new BusinessException("Cổng VNPay chưa được cấu hình (thiếu mã website hoặc chuỗi bí mật). Vui lòng chọn phương thức khác hoặc liên hệ shop.");

        var now = DateTime.UtcNow;
        var amount = decimal.Round(order.GrandTotal, 0, MidpointRounding.AwayFromZero);
        // Mã tham chiếu mới cho mỗi lần bấm (VNPay không cho trùng trong ngày) — chỉ chữ và số, bắt đầu bằng mã đơn để dễ tra.
        var txnRef = order.OrderCode + now.ToString("HHmmssfff");
        var txn = new PaymentTransaction
        {
            OrderId = order.Id, Provider = Provider, TxnRef = txnRef, Amount = amount,
            Status = PaymentTransaction.StatusPending, CreatedAt = now
        };
        await _uow.Repository<PaymentTransaction>().InsertAsync(txn, saveChanges: false);
        await _uow.SaveChangesAsync();

        var parameters = new Dictionary<string, string?>
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = _options.TmnCode.Trim(),
            ["vnp_Amount"] = ((long)amount * 100).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = "VND",
            ["vnp_TxnRef"] = txnRef,
            // Không dấu, không ký tự đặc biệt theo khuyến nghị của VNPay
            ["vnp_OrderInfo"] = "Thanh toan don hang " + order.OrderCode,
            ["vnp_OrderType"] = "other",
            ["vnp_Locale"] = "vn",
            ["vnp_ReturnUrl"] = _options.ReturnUrl,
            ["vnp_IpAddr"] = NormalizeIp(clientIp),
            ["vnp_CreateDate"] = VnPaySigner.VnTime(now),
            ["vnp_ExpireDate"] = VnPaySigner.VnTime(now.AddMinutes(Math.Clamp(_options.ExpireMinutes, 5, 60))),
        };

        _logger.LogInformation("Tạo giao dịch VNPay {TxnRef} cho đơn {OrderCode}, {Amount}đ.", txnRef, order.OrderCode, amount);
        return new VnPayPaymentUrlDto
        {
            PaymentUrl = VnPaySigner.CreateUrl(_options.PaymentUrl, parameters, _options.HashSecret.Trim()),
            TxnRef = txnRef,
            Amount = amount
        };
    }

    public async Task<VnPayResultDto> HandleCallbackAsync(IReadOnlyDictionary<string, string?> query)
    {
        if (!_options.IsConfigured || !VnPaySigner.Verify(query, _options.HashSecret.Trim()))
            return Result("97", "Invalid signature", reason: "Chữ ký dữ liệu không hợp lệ — bỏ qua.");

        string? Q(string key) => query.TryGetValue(key, out var v) ? v : null;
        if (!string.Equals(Q("vnp_TmnCode"), _options.TmnCode.Trim(), StringComparison.Ordinal))
            return Result("97", "Invalid signature", reason: "Sai mã website.");

        var txnRef = Q("vnp_TxnRef");
        var txn = string.IsNullOrEmpty(txnRef) ? null : await _uow.Repository<PaymentTransaction>().Entities
            .Include(t => t.Order).ThenInclude(o => o.Histories)
            .FirstOrDefaultAsync(t => t.TxnRef == txnRef);
        if (txn is null)
            return Result("01", "Order not found", reason: "Không tìm thấy giao dịch.");

        var order = txn.Order;
        if (!long.TryParse(Q("vnp_Amount"), out var paidX100) || paidX100 != (long)txn.Amount * 100)
            return Result("04", "Invalid amount", order, reason: "Số tiền không khớp với đơn hàng.");

        // Khóa đơn rồi mới xét: IPN và trang quay về đến cùng lúc thì bên sau chờ và thấy giao dịch đã ghi; thao tác khác trên
        // đơn cũng không làm hỏng lần ghi này (trước đây xung đột bị coi là "đã xử lý" → mất kết quả thanh toán).
        await _uow.BeginWithOrderLockAsync(txn);
        try
        {
            return await RecordAsync(txn, Q);
        }
        catch
        {
            await _uow.RollbackTransactionAsync();   // MVC trả mã 99 → VNPay gọi lại sau
            throw;
        }
    }

    private async Task<VnPayResultDto> RecordAsync(PaymentTransaction txn, Func<string, string?> Q)
    {
        var order = txn.Order;
        if (txn.Status != PaymentTransaction.StatusPending)
        {
            await _uow.RollbackTransactionAsync();
            return Result("02", "Order already confirmed", order, txn.Status == PaymentTransaction.StatusSucceeded,
                txn.Amount, VnPaySigner.Reason(txn.ResponseCode), txn.ProviderTransactionNo);
        }

        var responseCode = Q("vnp_ResponseCode");
        var success = responseCode == "00" && Q("vnp_TransactionStatus") == "00";
        var now = DateTime.UtcNow;

        txn.Status = success ? PaymentTransaction.StatusSucceeded : PaymentTransaction.StatusFailed;
        txn.ResponseCode = Trim(responseCode, 10);
        txn.TransactionStatus = Trim(Q("vnp_TransactionStatus"), 10);
        txn.ProviderTransactionNo = Trim(Q("vnp_TransactionNo"), 40);
        txn.BankCode = Trim(Q("vnp_BankCode"), 20);
        txn.PaidAt = success ? VnPaySigner.ParseVnTime(Q("vnp_PayDate")) ?? now : null;
        txn.UpdatedAt = now;

        order.UpdatedAt = now;
        var reason = VnPaySigner.Reason(responseCode);
        if (success)
        {
            var wasPaid = order.PaymentStatus == "Paid";
            order.PaymentStatus = "Paid";
            var note = $"Thanh toán VNPay thành công {txn.Amount.ToString("#,##0", ViCulture)}đ — mã GD {txn.ProviderTransactionNo}"
                       + (string.IsNullOrEmpty(txn.BankCode) ? "" : $", ngân hàng {txn.BankCode}");
            if (order.OrderStatus == "Cancelled")
                note += ". Đơn đã hủy trước đó — cần hoàn tiền cho khách.";
            else if (wasPaid)
                note += ". Đơn đã được xác nhận thanh toán trước đó — kiểm tra để hoàn tiền nếu thu trùng.";
            order.Histories.Add(new OrderStatusHistory
            {
                Status = PaidLabel, Note = note, IsEstimated = false, ChangedAt = now, ChangedBy = GatewayActor
            });
            if (!wasPaid && order.OrderStatus != "Cancelled")
                await _events.PublishAsync(new OrderMailRequested
                {
                    OrderId = order.Id, Kind = OrderMailRequested.PaymentReceived, RequestedAt = now
                });
        }
        else
        {
            order.Histories.Add(new OrderStatusHistory
            {
                Status = FailedLabel, Note = reason, IsEstimated = false, ChangedAt = now, ChangedBy = GatewayActor
            });
        }

        await _uow.CommitTransactionAsync();

        _logger.LogInformation("VNPay {TxnRef} đơn {OrderCode}: {Result} ({Code}).",
            txn.TxnRef, order.OrderCode, success ? "thành công" : "thất bại", responseCode);
        return Result("00", "Confirm Success", order, success, txn.Amount, reason, txn.ProviderTransactionNo);
    }

    private static VnPayResultDto Result(string code, string message, Order? order = null, bool success = false,
        decimal? amount = null, string? reason = null, string? transactionNo = null) => new()
    {
        RspCode = code, Message = message, OrderCode = order?.OrderCode, Success = success,
        PaymentStatus = order?.PaymentStatus, Amount = amount, Reason = reason, TransactionNo = transactionNo
    };

    private static string? Trim(string? value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..max];

    /// <summary>VNPay cần IPv4 hợp lệ: IPv6 nội bộ/::1 hoặc chuỗi lạ → 127.0.0.1; IPv4 bọc trong IPv6 → bóc ra.</summary>
    internal static string NormalizeIp(string? ip)
    {
        if (!IPAddress.TryParse(ip?.Trim(), out var addr)) return "127.0.0.1";
        if (addr.IsIPv4MappedToIPv6) addr = addr.MapToIPv4();
        return addr.AddressFamily == AddressFamily.InterNetwork ? addr.ToString() : "127.0.0.1";
    }
}
