using IchiEShop.Application.Common;
using IchiEShop.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchiEShop.Services.Services;

/// <summary>
/// Dịch vụ nền: cứ <see cref="SePayOptions.PollSeconds"/> giây hỏi SePay các giao dịch tiền vào gần đây để xác nhận đơn
/// chuyển khoản — khách đóng trang sau khi chuyển tiền thì đơn vẫn tự cập nhật. Không cần webhook (chạy được trên localhost).
/// </summary>
public class SePayPollingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly SePayOptions _options;
    private readonly ILogger<SePayPollingWorker> _logger;

    public SePayPollingWorker(IServiceScopeFactory scopes, IOptions<SePayOptions> options, ILogger<SePayPollingWorker> logger)
    {
        _scopes = scopes;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.IsConfigured || _options.PollSeconds <= 0)
        {
            _logger.LogInformation("SePay chưa cấu hình hoặc tắt quét nền — đơn chuyển khoản vẫn do admin xác nhận tay.");
            return;
        }
        var interval = TimeSpan.FromSeconds(Math.Clamp(_options.PollSeconds, 10, 600));
        _logger.LogInformation("Quét giao dịch SePay mỗi {Seconds} giây.", interval.TotalSeconds);

        // Chờ một nhịp cho CSDL / migration sẵn sàng.
        try { await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); } catch (OperationCanceledException) { return; }

        using var timer = new PeriodicTimer(interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var confirmed = await scope.ServiceProvider.GetRequiredService<ISePayService>().PollRecentAsync(stoppingToken);
                if (confirmed > 0) _logger.LogInformation("SePay: tự xác nhận {Count} đơn chuyển khoản.", confirmed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Quét SePay lỗi: {Error}", ex is BusinessException ? ex.Message : ex.GetType().Name);
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) break;
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
