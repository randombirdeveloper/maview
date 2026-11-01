using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Capture;
using RemoteDesk.Desktop;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Infrastructure;
using RemoteDesk.Input;
using RemoteDesk.Localization;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security;
using RemoteDesk.Sessions;
using RemoteDesk.Theming;
using RemoteDesk.Transport;

namespace RemoteDesk.Leak.Tests;

internal sealed class DesktopShellTestFixture
{
    private readonly string _repoRoot = LocateRepositoryRoot();

    public ServiceProvider BuildFullShellProvider(string tempDir)
    {
        var services = new ServiceCollection();
        var consentBridge = new ConsentModalBridge();
        services.AddSingleton(TimeProvider.System);
        services.AddRemoteDeskLocalization(Path.Combine(_repoRoot, "locales"));
        services.AddRemoteDeskTheming(Path.Combine(tempDir, "theme.json"));
        services.AddRemoteDeskInfrastructure($"Data Source={Path.Combine(tempDir, "sessions.db")};Pooling=False");
        services.AddRemoteDeskSessions(tempDir);
        services.AddRemoteDeskSecurity(Path.Combine(tempDir, "audit.jsonl"), consentBridge.PromptAsync);
        services.AddRemoteDeskCapture();
        services.AddRemoteDeskInput();
        services.AddRemoteDeskTransport();
        services.AddRemoteDeskExtensionHost();
        services.AddRemoteDeskDesktopShell(Path.Combine(tempDir, "prefs.json"), consentBridge);
        return services.BuildServiceProvider();
    }

    public void ConfigurePreferenceFlags(UserPreferencesStore prefs)
    {
        ArgumentNullException.ThrowIfNull(prefs);
        ArgumentException.ThrowIfNullOrWhiteSpace(_repoRoot);
        prefs.SetFlag(SettingsKeys.SessionHighFps, true);
        prefs.SetFlag(SettingsKeys.SessionHardwareAccel, false);
        prefs.SetFlag(SettingsKeys.SecurityLockOnEnd, true);
        prefs.SetFlag(SettingsKeys.SystemPreventSleep, true);
        prefs.SetFlag(SettingsKeys.SystemAutostart, false);
        prefs.SetFlag(SettingsKeys.SystemMinimizeToTray, false);
        prefs.SetFlag(SettingsKeys.SystemStartMinimized, true);
    }

    private static string LocateRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        return current?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
