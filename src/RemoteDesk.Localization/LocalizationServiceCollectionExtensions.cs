using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Catalog;
using RemoteDesk.Localization.Formatting;
using RemoteDesk.Localization.Resolution;
using RemoteDesk.Localization.Runtime;
using RemoteDesk.Localization.Sources;

namespace RemoteDesk.Localization;

public static class LocalizationServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskLocalization(
        this IServiceCollection services,
        string localesDirectoryPath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(localesDirectoryPath);

        services.AddSingleton<ILocaleSource>(_ => new JsonFolderLocaleSource(localesDirectoryPath));
        services.AddSingleton<ILocaleCatalog, LocaleCatalog>();
        services.AddSingleton<ILocaleResolver, FallbackChain>();
        services.AddSingleton<IMessageFormatter, MessageFormatter>();
        services.AddSingleton<LocalizationService>();
        services.AddSingleton<ILocalizationService>(sp => sp.GetRequiredService<LocalizationService>());
        services.AddSingleton<ILocalizer>(sp => sp.GetRequiredService<LocalizationService>());
        services.AddSingleton<ICultureFormatter, CultureFormatter>();
        return services;
    }
}
