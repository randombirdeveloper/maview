using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Localization;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Theming;
using RemoteDesk.Theming.Abstractions;

namespace RemoteDesk.Desktop;

internal sealed class App : Avalonia.Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var provider = BuildServices();
            desktop.MainWindow = new MainWindow(
                provider.GetRequiredService<ILocalizationService>(),
                provider.GetRequiredService<IThemeService>());
            desktop.Exit += (_, _) => provider.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        var localesPath = ResolveLocalesDirectory();
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RemoteDesk");
        Directory.CreateDirectory(appData);
        services.AddRemoteDeskLocalization(localesPath);
        services.AddRemoteDeskTheming(Path.Combine(appData, "theme.json"));
        return services.BuildServiceProvider();
    }

    private static string ResolveLocalesDirectory()
    {
        var local = Path.Combine(AppContext.BaseDirectory, "locales");
        if (Directory.Exists(local))
        {
            return local;
        }

        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !Directory.Exists(Path.Combine(current.FullName, "locales")))
        {
            current = current.Parent;
        }

        return Path.Combine(current?.FullName ?? AppContext.BaseDirectory, "locales");
    }
}
