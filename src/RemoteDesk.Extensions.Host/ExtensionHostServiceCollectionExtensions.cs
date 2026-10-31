using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Extensions.Host.Registry;

namespace RemoteDesk.Extensions.Host;

public static class ExtensionHostServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskExtensionHost(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<ContributionRegistry>();
        services.AddSingleton<IContributionRegistry>(sp => sp.GetRequiredService<ContributionRegistry>());
        services.AddSingleton<IExtensionHost, ExtensionHost>();
        return services;
    }
}
