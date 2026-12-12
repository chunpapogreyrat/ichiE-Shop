using Microsoft.Extensions.Caching.Memory;

namespace IchiEShop.Identity.Application.Services;

/// <summary>
/// Bộ đếm theo khung thời gian trong bộ nhớ (khung bắt đầu từ lần đầu được đếm) — dùng chung cho các chức năng gửi mã OTP
/// để giới hạn số mã gửi và số lần nhập sai. So thời gian bằng đồng hồ truyền vào (test thay được); hạn của mục trong bộ nhớ
/// chỉ để dọn rác.
/// </summary>
internal sealed class RateWindow(IMemoryCache cache, TimeProvider time)
{
    private sealed class Window
    {
        public DateTimeOffset Start;
        public int Count;
    }

    /// <summary>Số đếm hiện tại của khung (0 nếu chưa có hoặc khung đã hết).</summary>
    public int Count(string key, TimeSpan length)
    {
        if (!cache.TryGetValue(key, out Window? w) || w is null) return 0;
        lock (w) return time.GetUtcNow() - w.Start >= length ? 0 : w.Count;
    }

    /// <summary>Cộng 1 vào khung (mở khung mới nếu khung cũ đã hết) và trả số đếm sau khi cộng.</summary>
    public int Hit(string key, TimeSpan length)
    {
        var now = time.GetUtcNow();
        var w = cache.GetOrCreate(key, e => { e.AbsoluteExpirationRelativeToNow = length; return new Window { Start = now }; })!;
        lock (w)
        {
            if (now - w.Start >= length) { w.Start = now; w.Count = 0; }
            return ++w.Count;
        }
    }
}
