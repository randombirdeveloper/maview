using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Transport.Streams;

namespace RemoteDesk.Transport;

public static class TransportServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskTransport(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTransient<ISecureChannel, LoopbackSecureChannel>();
        services.AddSingleton<ISignalingClient, SignalingClient>();
        services.AddSingleton<TcpPeerTransportNode>();
        services.AddSingleton<SessionTelemetryTracker>();
        return services;
    }
}
