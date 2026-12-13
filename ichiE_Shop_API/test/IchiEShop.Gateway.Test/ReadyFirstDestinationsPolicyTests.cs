using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Model;

namespace IchiEShop.Gateway.Test;

public class ReadyFirstDestinationsPolicyTests
{
    private static DestinationState Destination(string id, DestinationHealth active, DestinationHealth passive = DestinationHealth.Unknown)
    {
        var state = new DestinationState(id);
        state.Health.Active = active;
        state.Health.Passive = passive;
        return state;
    }

    private static string[] Available(params DestinationState[] all) =>
        [.. new ReadyFirstDestinationsPolicy().GetAvailalableDestinations(new ClusterConfig { ClusterId = "catalog" }, all).Select(d => d.DestinationId)];

    /// <summary>Nhân bản: bản cũ đang phục vụ, hai bản mới chưa được kiểm → khách vẫn chỉ vào bản cũ.</summary>
    [Fact]
    public void NewInstances_WaitForFirstSuccessfulProbe()
    {
        Assert.Equal(["cu"], Available(Destination("cu", DestinationHealth.Healthy),
            Destination("moi-1", DestinationHealth.Unknown), Destination("moi-2", DestinationHealth.Unknown)));

        Assert.Equal(["cu", "moi-1"], Available(Destination("cu", DestinationHealth.Healthy),
            Destination("moi-1", DestinationHealth.Healthy), Destination("moi-2", DestinationHealth.Unknown)));
    }

    /// <summary>Gateway vừa khởi động, chưa kiểm bản nào: vẫn phục vụ, không trả 503.</summary>
    [Fact]
    public void NothingProbedYet_AllUsed() =>
        Assert.Equal(["a", "b"], Available(Destination("a", DestinationHealth.Unknown), Destination("b", DestinationHealth.Unknown)));

    [Fact]
    public void UnhealthyInstances_NeverUsed()
    {
        Assert.Equal(["b"], Available(Destination("a", DestinationHealth.Unhealthy), Destination("b", DestinationHealth.Unknown)));
        Assert.Equal(["b"], Available(Destination("a", DestinationHealth.Healthy, DestinationHealth.Unhealthy),
            Destination("b", DestinationHealth.Healthy)));
        Assert.Empty(Available(Destination("a", DestinationHealth.Unhealthy)));
    }
}
