using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Capture;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Infrastructure;
using RemoteDesk.Input;
using RemoteDesk.Localization;
using RemoteDesk.Security;
using RemoteDesk.Sessions;
using RemoteDesk.Theming;
using RemoteDesk.Transport;

namespace RemoteDesk.Desktop;

internal sealed class App : Avalonia.Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var provider = BuildServices();
            var window = new MainWindow(
                provider.GetRequiredService<DesktopAppServices>(),
                provider.GetRequiredService<ActiveSessionController>(),
                provider.GetRequiredService<SessionBootstrapSeeder>());
            desktop.MainWindow = window;
            desktop.Exit += async (_, _) => await provider.DisposeAsync().ConfigureAwait(false);
            if (desktop.Args is not null && Array.Exists(desktop.Args, a => string.Equals(a, "--capture-docs", StringComparison.Ordinal)))
            {
                DocScreenshotGenerator.Attach(window, desktop, provider);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    internal static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        var appData = ResolveAppDataDirectory();
        var consentBridge = new ConsentModalBridge();
        services.AddSingleton(TimeProvider.System);
        RegisterCoreModules(services, appData, consentBridge);
        services.AddRemoteDeskDesktopShell(Path.Combine(appData, "preferences.json"), consentBridge);
        return services.BuildServiceProvider();
    }

    private static void RegisterCoreModules(
        ServiceCollection services,
        string appData,
        ConsentModalBridge consentBridge)
    {
        var dbPath = Path.Combine(appData, "sessions.db");
        services.AddRemoteDeskLocalization(ResolveLocalesDirectory());
        services.AddRemoteDeskTheming(Path.Combine(appData, "theme.json"));
        services.AddRemoteDeskInfrastructure($"Data Source={dbPath};Pooling=False");
        services.AddRemoteDeskSessions(appData);
        services.AddRemoteDeskSecurity(Path.Combine(appData, "audit.jsonl"), consentBridge.PromptAsync);
        services.AddRemoteDeskCapture();
        services.AddRemoteDeskInput();
        services.AddRemoteDeskTransport();
        services.AddRemoteDeskExtensionHost();
    }

    private static string ResolveAppDataDirectory()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Maview");
        Directory.CreateDirectory(appData);
        return appData;
    }

    private static string ResolveLocalesDirectory()
    {
        var local = Path.Combine(AppContext.BaseDirectory, "locales");
        if (File.Exists(Path.Combine(local, "en", "meta.json")))
        {
            return local;
        }

        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "locales", "en", "meta.json")))
        {
            current = current.Parent;
        }

        return Path.Combine(current?.FullName ?? AppContext.BaseDirectory, "locales");
    }
}
