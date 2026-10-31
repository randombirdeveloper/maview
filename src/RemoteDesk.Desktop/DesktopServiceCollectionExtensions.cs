using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Desktop.ViewModels;

namespace RemoteDesk.Desktop;

internal static class DesktopServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskDesktop(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTransient<SessionListViewModel>();
        services.AddTransient<SettingsViewModel>();
        return services;
    }
}
