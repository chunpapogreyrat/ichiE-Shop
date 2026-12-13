using System.Text.Json;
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
/// Thanh toán qua ví ZaloPay (API v2, môi trường thử) — thay cho MoMo vì MoMo đã đóng môi trường thử cho nhà phát triển.
/// <list type="number">
/// <item>Khách bấm thanh toán → <see cref="CreatePaymentUrlAsync"/> ghi một <see cref="PaymentTransaction"/> "Pending", gọi API
/// tạo đơn của ZaloPay (ký key1) và trả <c>order_url</c> — trang ZaloPay có mã QR (quét bằng app ZaloPay sandbox), thẻ ATM…</item>
/// <item>ZaloPay đưa khách về <c>/Checkout/ZaloPayReturn</c>: <see cref="HandleReturnAsync"/> kiểm checksum (key2) rồi gọi API tra
/// cứu (máy chủ shop → ZaloPay) để lấy kết quả thật. Nhờ vậy chạy localhost vẫn xác nhận được đơn dù không nhận callback.</item>
/// <item>Có địa chỉ công khai thì ZaloPay còn gọi callback (<see cref="HandleCallbackAsync"/>) — xử lý trùng chỉ ghi một lần.</item>
/// </list>
/// </summary>
public class ZaloPayService : IZaloPayService
{
    public const string Provider = "ZALOPAY";
    public const string GatewayActor = "Cổng ZaloPay";
    private const string PaidLabel = "Đã xác nhận thanh toán";
    private const string FailedLabel = "Thanh toán ZaloPay không thành công";
    private static readonly System.Globalization.CultureInfo ViCulture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    private readonly IUnitOfWork _uow;
    private readonly IIntegrationEvents _events;
    private readonly IZaloPayGateway _gateway;
    private readonly ZaloPayOptions _options;
    private readonly ILogger<ZaloPayService> _logger;

    public ZaloPayService(IUnitOfWork uow, IIntegrationEvents events, IZaloPayGateway gateway, IOptions<ZaloPayOptions> options,
        ILogger<ZaloPayService> logger)
    {
        _uow = uow;
        _events = events;
        _gateway = gateway;
        _options = options.Value;
        _logger = logger;
    }

    private string AppId => _options.AppId.Trim();
    private string Key1 => _options.Key1.Trim();
    private string Key2 => _options.Key2.Trim();

    public async Task<ZaloPayPaymentUrlDto?> CreatePaymentUrlAsync(string orderCode, OrderViewer viewer)
    {
        var order = await _uow.Repository<Order>().Entities.FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order is null || !OrderService.CanView(order, viewer)) return null;

        if (!string.Equals(order.PaymentMethod, Provider, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Đơn này không chọn thanh toán qua ZaloPay.");
        if (order.OrderStatus == "Cancelled")
            throw new BusinessException("Đơn đã hủy, không thể thanh toán.");
        if (order.PaymentStatus == "Paid")
            throw new BusinessException("Đơn này đã được thanh toán.");
        if (!_options.IsConfigured)
            throw new BusinessException("Cổng ZaloPay chưa được cấu hình (thiếu AppId hoặc khóa). Vui lòng chọn phương thức khác hoặc liên hệ shop.");

        var now = DateTime.UtcNow;
        var amount = decimal.Round(order.GrandTotal, 0, MidpointRounding.AwayFromZero);
        var appTransId = ZaloPaySigner.AppTransId(order.OrderCode, now);
        var txn = new PaymentTransaction
        {
            OrderId = order.Id, Provider = Provider, TxnRef = appTransId, Amount = amount,
            Status = PaymentTransaction.StatusPending, CreatedAt = now
        };
        await _uow.Repository<PaymentTransaction>().InsertAsync(txn, saveChanges: false);
        await _uow.SaveChangesAsync();

        var appUser = order.UserId is { Length: > 0 } uid ? (uid.Length <= 50 ? uid : uid[..50]) : "guest";
        var appTime = new DateTimeOffset(now).ToUnixTimeMilliseconds();
        // preferred_payment_method rỗng → trang ZaloPay cho khách chọn (QR ví ZaloPay, thẻ ATM, thẻ quốc tế).
        var embedData = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["redirecturl"] = _options.RedirectUrl,
            ["preferred_payment_method"] = Array.Empty<string>()
        });
        const string item = "[]";
        var form = new Dictionary<string, string>
        {
            ["app_id"] = AppId,
            ["app_trans_id"] = appTransId,
            ["app_user"] = appUser,
            ["app_time"] = appTime.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["amount"] = ((long)amount).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["item"] = item,
            ["embed_data"] = embedData,
            // Không dấu để hiện ổn trên mọi app ngân hàng
            ["description"] = $"ichiE Shop - Thanh toan don hang #{order.OrderCode}",
            ["bank_code"] = "",
            ["expire_duration_seconds"] = (Math.Clamp(_options.ExpireMinutes, 5, 60) * 60).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["mac"] = ZaloPaySigner.OrderMac(Key1, AppId, appTransId, appUser, (long)amount, appTime, embedData, item),
        };
        if (!string.IsNullOrWhiteSpace(_options.CallbackUrl)) form["callback_url"] = _options.CallbackUrl.Trim();

        ZaloPayCreateResponse response;
        try
        {
            response = await _gateway.CreateOrderAsync(form);
        }
        catch (BusinessException)
        {
            await MarkFailedAsync(txn, "Không kết nối được ZaloPay khi tạo đơn");
            throw;
        }

        if (response.ReturnCode != 1 || string.IsNullOrWhiteSpace(response.OrderUrl))
        {
            var why = response.SubReturnMessage ?? response.ReturnMessage ?? "không rõ lý do";
            _logger.LogWarning("ZaloPay từ chối tạo đơn {AppTransId}: {Code} {SubCode}.", appTransId, response.ReturnCode, response.SubReturnCode);
            await MarkFailedAsync(txn, "ZaloPay từ chối tạo đơn: " + why, response.SubReturnCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
            throw new BusinessException($"ZaloPay chưa tạo được giao dịch ({why}). Vui lòng thử lại hoặc chọn phương thức khác.");
        }

        _logger.LogInformation("Tạo giao dịch ZaloPay {AppTransId} cho đơn {OrderCode}, {Amount}đ.", appTransId, order.OrderCode, amount);
        return new ZaloPayPaymentUrlDto { PaymentUrl = response.OrderUrl!, AppTransId = appTransId, Amount = amount };
    }

    public async Task<ZaloPayResultDto> HandleReturnAsync(IReadOnlyDictionary<string, string?> query)
    {
        string? Q(string key) => query.TryGetValue(key, out var v) ? v : null;
        if (!_options.IsConfigured || !ZaloPaySigner.VerifyRedirect(query, Key2) || Q("appid") != AppId)
            return new ZaloPayResultDto { Reason = "Dữ liệu ZaloPay gửi về không hợp lệ — bỏ qua." };

        var txn = await FindAsync(Q("apptransid"));
        if (txn is null)
            return new ZaloPayResultDto { Reason = "Không tìm thấy giao dịch." };
        if (txn.Status != PaymentTransaction.StatusPending)
            return Done(txn, txn.Status == PaymentTransaction.StatusSucceeded, txn.ResponseCode);

        // Không tin riêng tham số trên đường dẫn: hỏi lại ZaloPay kết quả thật của giao dịch.
        ZaloPayQueryResponse status;
        try
        {
            status = await _gateway.QueryAsync(new Dictionary<string, string>
            {
                ["app_id"] = AppId,
                ["app_trans_id"] = txn.TxnRef,
                ["mac"] = ZaloPaySigner.QueryMac(Key1, AppId, txn.TxnRef),
            });
        }
        catch (BusinessException)
        {
            return Pending(txn, processing: true, "Chưa hỏi được kết quả từ ZaloPay — bạn tải lại trang sau ít giây.");
        }

        switch (status.ReturnCode)
        {
            case 1 when status.Amount != (long)txn.Amount:
                _logger.LogWarning("ZaloPay {AppTransId}: số tiền {Paid} khác {Expected}.", txn.TxnRef, status.Amount, txn.Amount);
                return Pending(txn, processing: false, "Số tiền ZaloPay báo không khớp với đơn hàng — shop sẽ kiểm tra.");
            case 1:
                return await RecordAsync(txn, success: true, zpTransId: status.ZpTransId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    channel: Q("pmcid"), bank: Q("bankcode"), code: "1", reason: ZaloPaySigner.Reason(1, null));
            case 2:
                return await RecordAsync(txn, success: false, zpTransId: null, channel: Q("pmcid"), bank: Q("bankcode"),
                    code: status.SubReturnCode.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    reason: ZaloPaySigner.Reason(2, status.SubReturnMessage ?? status.ReturnMessage));
            default:
                // 3: chưa thanh toán hoặc đang xử lý. Khách đóng trang ZaloPay (status trên đường dẫn khác 1) → chưa trả tiền.
                return Q("status") == "1" || status.IsProcessing
                    ? Pending(txn, processing: true, ZaloPaySigner.Reason(3, null) + " — bạn tải lại trang sau ít giây.")
                    : Pending(txn, processing: false, "Bạn chưa hoàn tất thanh toán ZaloPay");
        }
    }

    public async Task<ZaloPayCallbackResponse> HandleCallbackAsync(ZaloPayCallbackDto callback)
    {
        if (!_options.IsConfigured || !ZaloPaySigner.VerifyCallback(callback.Data, callback.Mac, Key2))
            return new ZaloPayCallbackResponse { ReturnCode = -1, ReturnMessage = "mac not equal" };

        string? appTransId;
        long amount, zpTransId;
        int channel;
        try
        {
            using var doc = JsonDocument.Parse(callback.Data!);
            var root = doc.RootElement;
            appTransId = root.TryGetProperty("app_trans_id", out var t) ? t.GetString() : null;
            amount = root.TryGetProperty("amount", out var a) ? a.GetInt64() : -1;
            zpTransId = root.TryGetProperty("zp_trans_id", out var z) ? z.GetInt64() : 0;
            channel = root.TryGetProperty("channel", out var c) ? c.GetInt32() : 0;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return new ZaloPayCallbackResponse { ReturnCode = 0, ReturnMessage = "invalid data" };
        }

        var txn = await FindAsync(appTransId);
        if (txn is null)
            return new ZaloPayCallbackResponse { ReturnCode = 0, ReturnMessage = "transaction not found" };
        if (txn.Status == PaymentTransaction.StatusSucceeded)
            return new ZaloPayCallbackResponse { ReturnCode = 2, ReturnMessage = "already processed" };
        if (amount != (long)txn.Amount)
        {
            _logger.LogWarning("Callback ZaloPay {AppTransId}: số tiền {Paid} khác {Expected}.", txn.TxnRef, amount, txn.Amount);
            return new ZaloPayCallbackResponse { ReturnCode = 0, ReturnMessage = "amount mismatch" };
        }

        var r = await RecordAsync(txn, success: true, zpTransId: zpTransId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            channel: channel.ToString(System.Globalization.CultureInfo.InvariantCulture), bank: null, code: "1",
            reason: ZaloPaySigner.Reason(1, null));
        return r.Success
            ? new ZaloPayCallbackResponse { ReturnCode = 1, ReturnMessage = "success" }
            : new ZaloPayCallbackResponse { ReturnCode = 2, ReturnMessage = "already processed" };
    }

    private Task<PaymentTransaction?> FindAsync(string? appTransId) =>
        string.IsNullOrEmpty(appTransId)
            ? Task.FromResult<PaymentTransaction?>(null)
            : _uow.Repository<PaymentTransaction>().Entities
                .Include(t => t.Order).ThenInclude(o => o.Histories)
                .FirstOrDefaultAsync(t => t.TxnRef == appTransId && t.Provider == Provider);

    /// <summary>Ghi kết quả (thành công / thất bại) vào giao dịch và đơn — giống VNPay: lịch sử đơn, thư "Đã nhận thanh toán".</summary>
    private async Task<ZaloPayResultDto> RecordAsync(PaymentTransaction txn, bool success, string? zpTransId, string? channel,
        string? bank, string code, string reason)
    {
        // Khóa đơn rồi mới xét — như VnPayService: không để thao tác khác trên đơn làm mất kết quả thanh toán.
        await _uow.BeginWithOrderLockAsync(txn);
        try
        {
            return await RecordLockedAsync(txn, success, zpTransId, channel, bank, code, reason);
        }
        catch
        {
            await _uow.RollbackTransactionAsync();   // callback trả mã 0 → ZaloPay gọi lại sau
            throw;
        }
    }

    private async Task<ZaloPayResultDto> RecordLockedAsync(PaymentTransaction txn, bool success, string? zpTransId, string? channel,
        string? bank, string code, string reason)
    {
        // Bên kia (callback hoặc trang quay về) đã ghi xong trong lúc chờ. Riêng "thất bại" rồi mới báo "thành công" thì vẫn ghi.
        if (txn.Status == PaymentTransaction.StatusSucceeded || (txn.Status == PaymentTransaction.StatusFailed && !success))
        {
            await _uow.RollbackTransactionAsync();
            return Done(txn, txn.Status == PaymentTransaction.StatusSucceeded, txn.ResponseCode);
        }

        var order = txn.Order;
        var now = DateTime.UtcNow;
        txn.Status = success ? PaymentTransaction.StatusSucceeded : PaymentTransaction.StatusFailed;
        txn.ResponseCode = Trim(code, 10);
        txn.TransactionStatus = Trim(channel, 10);
        txn.ProviderTransactionNo = Trim(zpTransId, 40);
        txn.BankCode = Trim(bank, 20);
        txn.PaidAt = success ? now : null;
        txn.UpdatedAt = now;

        order.UpdatedAt = now;
        if (success)
        {
            var wasPaid = order.PaymentStatus == "Paid";
            order.PaymentStatus = "Paid";
            var note = $"Thanh toán ZaloPay thành công {txn.Amount.ToString("#,##0", ViCulture)}đ — mã GD {txn.ProviderTransactionNo}";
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

        _logger.LogInformation("ZaloPay {AppTransId} đơn {OrderCode}: {Result}.", txn.TxnRef, order.OrderCode, success ? "thành công" : "thất bại");
        return Done(txn, success, code, reason);
    }

    private async Task MarkFailedAsync(PaymentTransaction txn, string reason, string? code = null)
    {
        txn.Status = PaymentTransaction.StatusFailed;
        txn.ResponseCode = Trim(code, 10);
        txn.UpdatedAt = DateTime.UtcNow;
        try { await _uow.SaveChangesAsync(); }
        catch (DbUpdateException ex) { _logger.LogWarning(ex, "Không ghi được trạng thái lỗi cho {AppTransId} ({Reason}).", txn.TxnRef, reason); }
    }

    private static ZaloPayResultDto Done(PaymentTransaction txn, bool success, string? code, string? reason = null) => new()
    {
        Valid = true, OrderCode = txn.Order.OrderCode, Success = success, PaymentStatus = txn.Order.PaymentStatus,
        Amount = txn.Amount, TransactionNo = txn.ProviderTransactionNo,
        Reason = reason ?? (success ? ZaloPaySigner.Reason(1, null) : "Giao dịch không thành công")
    };

    private static ZaloPayResultDto Pending(PaymentTransaction txn, bool processing, string reason) => new()
    {
        Valid = true, OrderCode = txn.Order.OrderCode, Success = false, Processing = processing,
        PaymentStatus = txn.Order.PaymentStatus, Amount = txn.Amount, Reason = reason
    };

    private static string? Trim(string? value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..max];
}
