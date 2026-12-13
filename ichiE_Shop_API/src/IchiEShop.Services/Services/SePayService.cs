using System.Collections.Concurrent;
using System.Globalization;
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
/// Tự xác nhận đơn "Chuyển khoản ngân hàng" bằng SePay (đọc biến động số dư tài khoản của shop):
/// <list type="number">
/// <item>Trang thành công / chi tiết đơn hiện mã VietQR: đúng số tiền, nội dung = mã đơn.</item>
/// <item>Tiền về → SePay ghi giao dịch. Shop biết qua hai đường: trang của khách hỏi ngay theo mã đơn (<see cref="CheckAsync"/>)
/// và dịch vụ nền quét định kỳ (<see cref="PollRecentAsync"/>) — chạy localhost được vì shop chủ động hỏi SePay.</item>
/// <item><see cref="ApplyAsync"/> tìm mã đơn trong nội dung, so số tiền rồi đánh dấu đơn đã thanh toán; mỗi giao dịch (theo mã
/// tham chiếu ngân hàng) chỉ ghi một lần.</item>
/// </list>
/// </summary>
public class SePayService : ISePayService
{
    public const string Provider = "SEPAY";
    public const string BankMethod = "BANK";
    public const string GatewayActor = "SePay (chuyển khoản)";
    /// <summary>Mã kết quả của giao dịch chuyển thiếu tiền.</summary>
    public const string ShortCode = "SHORT";
    private const string PaidLabel = "Đã xác nhận thanh toán";
    private const string ShortLabel = "Nhận chuyển khoản chưa đủ";
    private static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(4);
    // Trang thành công hỏi vài giây một lần — chặn bớt để không vượt giới hạn 3 yêu cầu/giây của SePay.
    private static readonly ConcurrentDictionary<string, DateTime> LastCheck = new(StringComparer.OrdinalIgnoreCase);

    private readonly IUnitOfWork _uow;
    private readonly IIntegrationEvents _events;
    private readonly ISePayGateway _gateway;
    private readonly SePayOptions _options;
    private readonly ILogger<SePayService> _logger;

    public SePayService(IUnitOfWork uow, IIntegrationEvents events, ISePayGateway gateway, IOptions<SePayOptions> options,
        ILogger<SePayService> logger)
    {
        _uow = uow;
        _events = events;
        _gateway = gateway;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<BankTransferInfoDto?> GetInfoAsync(string orderCode, OrderViewer viewer)
    {
        var order = await FindOrderAsync(orderCode, viewer);
        return order is null ? null : await BuildInfoAsync(order);
    }

    public async Task<BankTransferInfoDto?> CheckAsync(string orderCode, OrderViewer viewer)
    {
        var order = await FindOrderAsync(orderCode, viewer);
        if (order is null) return null;

        var now = DateTime.UtcNow;
        if (_options.IsConfigured && order.PaymentStatus != "Paid" && order.OrderStatus != "Cancelled"
            && (!LastCheck.TryGetValue(order.OrderCode, out var last) || now - last >= CheckInterval))
        {
            LastCheck[order.OrderCode] = now;
            try
            {
                var txs = await _gateway.ListIncomingAsync(order.OrderCode, order.CreatedAt.AddHours(-1));
                foreach (var tx in txs) await ApplyAsync(tx);
            }
            catch (BusinessException ex)
            {
                _logger.LogInformation("Hỏi SePay cho đơn {OrderCode} chưa được: {Reason}", order.OrderCode, ex.Message);
            }
            order = await FindOrderAsync(orderCode, viewer) ?? order;
        }
        return await BuildInfoAsync(order);
    }

    public async Task<int> PollRecentAsync(CancellationToken ct = default)
    {
        if (!_options.IsConfigured) return 0;
        var txs = await _gateway.ListIncomingAsync(null, DateTime.UtcNow.AddDays(-2), ct);
        var confirmed = 0;
        foreach (var tx in txs)
        {
            ct.ThrowIfCancellationRequested();
            if (await ApplyAsync(tx)) confirmed++;
        }
        return confirmed;
    }

    public async Task<bool> ApplyAsync(SePayTransaction tx)
    {
        if (!_options.IsConfigured || tx.AmountIn <= 0 || !string.Equals(tx.TransferType ?? "in", "in", StringComparison.OrdinalIgnoreCase))
            return false;
        // Chỉ tính tiền vào đúng tài khoản của shop (công ty có thể liên kết nhiều tài khoản).
        if (!string.IsNullOrWhiteSpace(tx.AccountNumber) && tx.AccountNumber.Trim() != _options.AccountNumber.Trim())
            return false;

        var codes = SePayMatcher.OrderCodes(tx.Content);
        if (codes.Count == 0) return false;

        // Mã tham chiếu ngân hàng giống nhau dù đọc qua API hay webhook → dùng làm khóa chống ghi trùng.
        var txnRef = Trim(string.IsNullOrWhiteSpace(tx.ReferenceNumber) ? tx.Id : tx.ReferenceNumber, 40);
        if (string.IsNullOrEmpty(txnRef)) return false;
        var payments = _uow.Repository<PaymentTransaction>();
        if (await payments.Entities.AnyAsync(t => t.TxnRef == txnRef)) return false;

        var order = await _uow.Repository<Order>().Entities.Include(o => o.Histories)
            .FirstOrDefaultAsync(o => codes.Contains(o.OrderCode) && o.PaymentMethod == BankMethod);
        if (order is null) return false;

        var now = DateTime.UtcNow;
        var expected = decimal.Round(order.GrandTotal, 0, MidpointRounding.AwayFromZero);
        var received = (decimal)tx.AmountIn;
        var enough = received >= expected;
        var wasPaid = order.PaymentStatus == "Paid";

        await payments.InsertAsync(new PaymentTransaction
        {
            OrderId = order.Id, Provider = Provider, TxnRef = txnRef, Amount = received,
            Status = enough ? PaymentTransaction.StatusSucceeded : PaymentTransaction.StatusFailed,
            ResponseCode = enough ? "OK" : ShortCode, ProviderTransactionNo = Trim(tx.Id, 40), BankCode = Trim(tx.BankBrandName, 20),
            PaidAt = ParseVnTime(tx.TransactionDate) ?? now, CreatedAt = now, UpdatedAt = now
        }, saveChanges: false);

        order.UpdatedAt = now;   // đụng RowVersion: hai đường (quét nền + trang khách) cùng ghi thì bên sau bị xung đột
        var money = received.ToString("#,##0", ViCulture) + "đ";
        if (enough)
        {
            order.PaymentStatus = "Paid";
            var note = $"Nhận chuyển khoản {money} — mã GD {txnRef}";
            if (received > expected) note += $" (khách chuyển dư {(received - expected).ToString("#,##0", ViCulture)}đ)";
            if (order.OrderStatus == "Cancelled") note += ". Đơn đã hủy trước đó — cần hoàn tiền cho khách.";
            else if (wasPaid) note += ". Đơn đã được xác nhận thanh toán trước đó — kiểm tra để hoàn tiền nếu thu trùng.";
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
                Status = ShortLabel, IsEstimated = false, ChangedAt = now, ChangedBy = GatewayActor,
                Note = $"Nhận {money}, đơn cần {expected.ToString("#,##0", ViCulture)}đ (thiếu {(expected - received).ToString("#,##0", ViCulture)}đ) — mã GD {txnRef}. Admin liên hệ khách."
            });
        }

        try
        {
            await _uow.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Giao dịch vừa được đường kia ghi (trùng TxnRef / RowVersion) — coi như đã xử lý.
            _logger.LogInformation("Giao dịch SePay {TxnRef} đã được xử lý song song.", txnRef);
            return false;
        }

        _logger.LogInformation("SePay {TxnRef}: đơn {OrderCode} nhận {Amount} ({Result}).", txnRef, order.OrderCode, money,
            enough ? "đủ tiền" : "thiếu tiền");
        return enough && !wasPaid;
    }

    private async Task<Order?> FindOrderAsync(string orderCode, OrderViewer viewer)
    {
        var order = await _uow.Repository<Order>().Entities.AsNoTracking().FirstOrDefaultAsync(o => o.OrderCode == orderCode);
        if (order is null || !OrderService.CanView(order, viewer)) return null;
        return string.Equals(order.PaymentMethod, BankMethod, StringComparison.OrdinalIgnoreCase) ? order : null;
    }

    private async Task<BankTransferInfoDto> BuildInfoAsync(Order order)
    {
        var amount = decimal.Round(order.GrandTotal, 0, MidpointRounding.AwayFromZero);
        var info = new BankTransferInfoDto
        {
            Configured = _options.IsConfigured, Paid = order.PaymentStatus == "Paid", OrderCode = order.OrderCode,
            Amount = amount, Content = order.OrderCode
        };
        if (!_options.IsConfigured) return info;

        info.BankName = string.IsNullOrWhiteSpace(_options.BankDisplayName) ? _options.Bank.Trim() : _options.BankDisplayName.Trim();
        info.AccountNumber = _options.AccountNumber.Trim();
        info.AccountName = string.IsNullOrWhiteSpace(_options.AccountName) ? null : _options.AccountName.Trim();
        info.QrUrl = SePayMatcher.QrUrl(_options, amount, order.OrderCode);

        if (!info.Paid)
        {
            var shortPaid = await _uow.Repository<PaymentTransaction>().Entities.AsNoTracking()
                .Where(t => t.OrderId == order.Id && t.Provider == Provider && t.Status == PaymentTransaction.StatusFailed)
                .SumAsync(t => (decimal?)t.Amount) ?? 0m;
            if (shortPaid > 0)
                info.Notice = $"Shop đã nhận {shortPaid.ToString("#,##0", ViCulture)}đ, chưa đủ số tiền đơn hàng. Vui lòng liên hệ shop để được hỗ trợ.";
        }
        return info;
    }

    /// <summary>"2026-12-11 22:50:24" (giờ Việt Nam) → UTC.</summary>
    public static DateTime? ParseVnTime(string? value) =>
        DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var vn)
            ? DateTime.SpecifyKind(vn.AddHours(-7), DateTimeKind.Utc)
            : null;

    private static string? Trim(string? value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Trim().Length <= max ? value.Trim() : value.Trim()[..max];
}
