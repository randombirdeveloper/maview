using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Application;
using RemoteDesk.Capture;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Desktop.ViewModels;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Input;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Consent;
using RemoteDesk.Security.Indicator;
using RemoteDesk.Security.Pairing;
using RemoteDesk.Sessions.Abstractions;
using RemoteDesk.Sessions.Catalog;
using RemoteDesk.Sessions.Retention;
using RemoteDesk.Sessions.Thumbnails;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Transport;
using RemoteDesk.Transport.Streams;
using IContributionRegistry = RemoteDesk.Extensions.Host.Registry.IContributionRegistry;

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

    public static IServiceCollection AddRemoteDeskDesktopShell(
        this IServiceCollection services,
        string preferencesFilePath,
        ConsentModalBridge consentBridge)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(preferencesFilePath);
        ArgumentNullException.ThrowIfNull(consentBridge);
        services.AddRemoteDeskDesktop();
        services.AddSingleton(consentBridge);
        services.AddSingleton(sp => new UserPreferencesStore(
            preferencesFilePath,
            sp.GetRequiredService<UnattendedAccessPolicy>()));
        services.AddSingleton<ExtensionCatalogBootstrapper>();
        services.AddSingleton(BuildDesktopAppServices);
        services.AddSingleton<SessionBootstrapSeeder>();
        services.AddSingleton<ActiveSessionController>();
        return services;
    }

    private static DesktopAppServices BuildDesktopAppServices(IServiceProvider sp) =>
        new()
        {
            Localization = sp.GetRequiredService<ILocalizationService>(),
            CultureFormatter = sp.GetRequiredService<ICultureFormatter>(),
            ThemeService = sp.GetRequiredService<IThemeService>(),
            SessionRepository = sp.GetRequiredService<ISessionRepository>(),
            SessionCatalog = sp.GetRequiredService<ISessionCatalog>(),
            ThumbnailStore = sp.GetRequiredService<IThumbnailStore>(),
            ThumbnailCache = sp.GetRequiredService<BoundedThumbnailCache>(),
            TitleFormatter = sp.GetRequiredService<SessionTitleFormatter>(),
            RetentionSweeper = sp.GetRequiredService<RetentionSweeper>(),
            StartSessionHandler = sp.GetRequiredService<IStartSessionHandler>(),
            ConsentGate = sp.GetRequiredService<IConsentGate>(),
            UnattendedPolicy = sp.GetRequiredService<UnattendedAccessPolicy>(),
            SessionIndicator = sp.GetRequiredService<ISessionIndicator>(),
            AuditLog = sp.GetRequiredService<IAuditLog>(),
            PairingGenerator = sp.GetRequiredService<PairingCodeGenerator>(),
            PairingValidator = sp.GetRequiredService<PairingCodeValidator>(),
            FrameSource = sp.GetRequiredService<IFrameSource>(),
            InputInjector = sp.GetRequiredService<IInputInjector>(),
            SecureChannel = sp.GetRequiredService<ISecureChannel>(),
            SignalingClient = sp.GetRequiredService<ISignalingClient>(),
            PeerTransportNode = sp.GetRequiredService<TcpPeerTransportNode>(),
            TelemetryTracker = sp.GetRequiredService<SessionTelemetryTracker>(),
            ExtensionHost = sp.GetRequiredService<IExtensionHost>(),
            Contributions = sp.GetRequiredService<IContributionRegistry>(),
            Preferences = sp.GetRequiredService<UserPreferencesStore>(),
            ExtensionBootstrapper = sp.GetRequiredService<ExtensionCatalogBootstrapper>(),
            ConsentBridge = sp.GetRequiredService<ConsentModalBridge>(),
            TimeProvider = sp.GetRequiredService<TimeProvider>()
        };
}
