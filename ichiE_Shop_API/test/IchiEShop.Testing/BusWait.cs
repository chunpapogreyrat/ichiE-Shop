using MassTransit.Testing;
using Xunit;

namespace IchiEShop.Testing;

/// <summary>
/// Chờ sự kiện trên bus thử nghiệm của MassTransit. KHÔNG dùng <c>harness.Published.Any(...)</c> / <c>Consumed.Any(...)</c>:
/// khi bus đã "nhàn rỗi" một lúc (các test HTTP chạy trước không gửi tin), chúng trả false ngay lập tức dù sự kiện sắp tới
/// → test chạy riêng thì đạt, chạy cả lớp thì trượt. Ở đây tự hỏi lại mỗi 50ms cho tới hạn.
/// </summary>
public static class BusWait
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

    /// <summary>Chờ tới khi có ít nhất <paramref name="count"/> sự kiện <typeparamref name="T"/> đã PHÁT thỏa điều kiện; trả danh sách đó.</summary>
    public static Task<IReadOnlyList<T>> PublishedAsync<T>(ITestHarness harness, Func<T, bool>? match = null, int count = 1, TimeSpan? timeout = null)
        where T : class =>
        WaitAsync(() => harness.Published.Select<T>().Select(m => m.Context.Message).Where(m => match is null || match(m)).ToList(),
            count, timeout, $"phát {typeof(T).Name}");

    /// <summary>Chờ tới khi có ít nhất <paramref name="count"/> sự kiện <typeparamref name="T"/> đã được consumer XỬ LÝ xong.</summary>
    public static Task<IReadOnlyList<T>> ConsumedAsync<T>(ITestHarness harness, Func<T, bool>? match = null, int count = 1, TimeSpan? timeout = null)
        where T : class =>
        WaitAsync(() => harness.Consumed.Select<T>().Select(m => m.Context.Message).Where(m => match is null || match(m)).ToList(),
            count, timeout, $"xử lý {typeof(T).Name}");

    private static async Task<IReadOnlyList<T>> WaitAsync<T>(Func<List<T>> read, int count, TimeSpan? timeout, string what)
    {
        var deadline = DateTime.UtcNow + (timeout ?? DefaultTimeout);
        while (true)
        {
            var found = read();
            if (found.Count >= count) return found;
            Assert.True(DateTime.UtcNow < deadline, $"Hết giờ chờ {what}: mới thấy {found.Count}/{count}.");
            await Task.Delay(50);
        }
    }
}
