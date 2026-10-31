using Microsoft.Extensions.DependencyInjection;

namespace RemoteDesk.Capture;

public static class CaptureServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskCapture(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<FramePool>();
        services.AddSingleton<SimulatedDesktopFrameSource>();
        services.AddSingleton<IFrameSource, DesktopScreenFrameSource>();
        return services;
    }
}
