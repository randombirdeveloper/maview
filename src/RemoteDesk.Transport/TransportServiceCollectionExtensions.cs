using Microsoft.Extensions.DependencyInjection;

namespace RemoteDesk.Transport;

public static class TransportServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskTransport(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTransient<ISecureChannel, LoopbackSecureChannel>();
        return services;
    }
}
