using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;

namespace IchiEShop.Messaging;

/// <summary>
/// Chạy migration lúc khởi động service, có thử lại khi SQL Server chưa sẵn sàng.
/// </summary>
/// <remarks>
/// Vì sao cần: SQL Server trả lời được (<c>SELECT 1</c> trên <c>master</c> thành công, health check báo "khỏe") TRƯỚC khi các
/// CSDL người dùng khôi phục xong. Lúc đó EF mở thử CSDL của service không được nên tưởng CSDL chưa tồn tại và phát lệnh
/// <c>CREATE DATABASE</c>; tới khi lệnh chạy thì CSDL đã online → lỗi 1801 "Database ... already exists" và service **chết**.
/// Đã gặp thật ngày 30/10/2026: cả 4 service cùng chết một lần khi khởi động lại cụm Docker (container tự chạy lại nên
/// lần hai mới lên được). Trên IIS không có cơ chế tự chạy lại thì service sẽ nằm im.
/// Trường hợp tương tự: nhiều bản của cùng một service cùng khởi động trên CSDL trống và đua nhau tạo CSDL.
/// </remarks>
public static class DatabaseStartup
{
    /// <summary>Mã lỗi SQL Server đáng thử lại lúc khởi động (CSDL đang khôi phục, đang được bên khác tạo, hết thời gian chờ…).</summary>
    private static readonly HashSet<int> RetryableErrors = new()
    {
        1801,   // Database '...' already exists — bên khác (hoặc chính SQL Server) vừa tạo xong
        4060,   // Cannot open database requested by the login
        233,    // Không có tiến trình nào ở đầu kia của ống dẫn
        -2,     // Hết thời gian chờ
        53, 40, // Không tới được máy chủ
        10928, 10929, 40197, 40501, 40613, // Máy chủ bận / CSDL chưa dùng được
        18401,  // Máy chủ đang khởi động
    };

    public static Task MigrateWithRetryAsync(
        this DatabaseFacade database,
        string serviceName,
        ILogger? logger = null,
        int maxAttempts = 12,
        CancellationToken cancellationToken = default)
        => RunWithRetryAsync(database.MigrateAsync, IsRetryable, serviceName, logger, maxAttempts,
            attempt => TimeSpan.FromSeconds(Math.Min(2 * attempt, 10)), cancellationToken);

    /// <summary>Phần vòng lặp thử lại, tách riêng để kiểm thử được mà không cần SQL Server thật.</summary>
    public static async Task RunWithRetryAsync(
        Func<CancellationToken, Task> action,
        Func<Exception, bool> shouldRetry,
        string serviceName,
        ILogger? logger,
        int maxAttempts,
        Func<int, TimeSpan> delayFor,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await action(cancellationToken);
                if (attempt > 1)
                    logger?.LogInformation("[{Service}] Chạy migration thành công ở lần thử {Attempt}.", serviceName, attempt);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && shouldRetry(ex))
            {
                var delay = delayFor(attempt);
                logger?.LogWarning(
                    "[{Service}] CSDL chưa sẵn sàng (lần {Attempt}/{Max}): {Message}. Thử lại sau {Delay} giây.",
                    serviceName, attempt, maxAttempts, Root(ex).Message, delay.TotalSeconds);
                if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
            }
        }
    }

    /// <summary>Lỗi này có phải "CSDL chưa sẵn sàng" (đáng thử lại) hay là lỗi thật của migration?</summary>
    public static bool IsRetryable(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException!)
        {
            if (e is SqlException sql && (RetryableErrors.Contains(sql.Number) || sql.Errors.Cast<SqlError>().Any(x => RetryableErrors.Contains(x.Number))))
                return true;
            if (e.InnerException is null) break;
        }
        return false;
    }

    private static Exception Root(Exception ex)
    {
        var e = ex;
        while (e.InnerException is not null) e = e.InnerException;
        return e;
    }
}
