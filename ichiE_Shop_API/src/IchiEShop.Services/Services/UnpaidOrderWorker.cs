using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Dịch vụ nền: định kỳ hủy đơn chọn trả trước (VNPay, ZaloPay, chuyển khoản) mà quá hạn vẫn chưa trả tiền, để hàng không bị
/// giữ mãi. Quy tắc ở <see cref="UnpaidOrderPolicy"/>, hạn giờ ở <see cref="OrderOptions.UnpaidExpireHours"/> (0 = tắt).
/// </summary>
public class UnpaidOrderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly UnpaidOrderPolicy _policy;
    private readonly OrderOptions _options;
    private readonly ILogger<UnpaidOrderWorker> _logger;

    public UnpaidOrderWorker(IServiceScopeFactory scopes, UnpaidOrderPolicy policy, IOptions<OrderOptions> options, ILogger<UnpaidOrderWorker> logger)
    {
        _scopes = scopes;
        _policy = policy;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_policy.Enabled)
        {
            _logger.LogInformation("Tự hủy đơn chưa thanh toán đang tắt (Orders:UnpaidExpireHours = 0).");
            return;
        }
        _logger.LogInformation("Tự hủy đơn chưa thanh toán sau {Hours} giờ ({Methods}).", _policy.HoldHours, string.Join(", ", _policy.Methods));

        try
        {
            // Máy chủ vừa bật lại sau thời gian nghỉ: để quét SePay chạy trước, tiền đã về thì ghi nhận chứ không hủy nhầm.
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Clamp(_options.UnpaidCheckMinutes, 1, 1440)));
            do await SweepAsync(stoppingToken);
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    /// <summary>Một lượt quét. Mỗi đơn một scope (DbContext riêng): một đơn lỗi không kéo theo các đơn còn lại.</summary>
    public async Task<int> SweepAsync(CancellationToken ct = default)
    {
        var cancelled = 0;
        try
        {
            IReadOnlyList<int> ids;
            using (var scope = _scopes.CreateScope())
                ids = await scope.ServiceProvider.GetRequiredService<IOrderService>().FindExpiredUnpaidAsync();

            foreach (var id in ids)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var scope = _scopes.CreateScope();
                    if (await scope.ServiceProvider.GetRequiredService<IOrderService>().CancelExpiredUnpaidAsync(id)) cancelled++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Thường là tiền vừa về đúng lúc hủy (xung đột RowVersion) — lượt sau xét lại.
                    _logger.LogWarning("Chưa hủy được đơn quá hạn #{OrderId}: {Error}", id, ex.GetType().Name);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Quét đơn quá hạn thanh toán lỗi.");
        }
        if (cancelled > 0) _logger.LogInformation("Đã tự hủy {Count} đơn quá hạn thanh toán.", cancelled);
        return cancelled;
    }
}
