using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Palettes;
using RemoteDesk.Theming.Persistence;
using RemoteDesk.Theming.Runtime;
using RemoteDesk.Theming.Schemes;

namespace RemoteDesk.Theming;

public static class ThemingServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskTheming(
        this IServiceCollection services,
        string themeFilePath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(themeFilePath);

        services.AddSingleton<IThemeStore>(_ => new JsonThemeStore(themeFilePath));
        services.AddSingleton<IThemeService>(sp => new ThemeService(
            CreateSchemeFactories(),
            CreatePaletteFactories(),
            sp.GetRequiredService<IThemeStore>()));
        return services;
    }

    internal static IReadOnlyList<Func<IBackgroundScheme>> CreateSchemeFactories() =>
    [
        static () => new LightScheme(),
        static () => new DarkScheme(),
        static () => new GrayScheme(),
        static () => new DarkGrayScheme()
    ];

    internal static IReadOnlyList<Func<IPrimaryPalette>> CreatePaletteFactories() =>
    [
        static () => new RedPalette(),
        static () => new GreenPalette(),
        static () => new BluePalette(),
        static () => new YellowPalette(),
        static () => new OrangePalette()
    ];
}
