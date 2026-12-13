using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Health;
using Yarp.ReverseProxy.Model;

namespace IchiEShop.Gateway;

/// <summary>
/// Bản nào đã trả lời kiểm tra sức khỏe thì mới nhận khách; bản vừa bật (chưa được kiểm lần nào) chỉ được dùng khi chưa có bản
/// nào khỏe. DNS của Docker có tên ngay khi container vừa khởi động, trước khi ứng dụng nghe cổng vài giây. Chính sách mặc định
/// của YARP (<c>HealthyAndUnknown</c>) coi "chưa biết" là dùng được nên mỗi lần nhân bản, khách gặp 502 cho tới khi bản mới
/// sẵn sàng hoặc bị đánh dấu hỏng.
/// </summary>
public sealed class ReadyFirstDestinationsPolicy : IAvailableDestinationsPolicy
{
    public const string PolicyName = "ReadyFirst";

    public string Name => PolicyName;

    // Tên hàm viết sai chính tả là của YARP 2.3.
    public IReadOnlyList<DestinationState> GetAvailalableDestinations(ClusterConfig config, IReadOnlyList<DestinationState> allDestinations)
    {
        var usable = allDestinations
            .Where(d => d.Health.Active != DestinationHealth.Unhealthy && d.Health.Passive != DestinationHealth.Unhealthy)
            .ToList();
        var ready = usable.Where(d => d.Health.Active == DestinationHealth.Healthy).ToList();
        return ready.Count > 0 ? ready : usable;
    }
}
