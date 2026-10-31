using RemoteDesk.Application;
using RemoteDesk.Capture;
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

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class DesktopAppServices
{
    public required ILocalizationService Localization { get; init; }

    public required ICultureFormatter CultureFormatter { get; init; }

    public required IThemeService ThemeService { get; init; }

    public required ISessionRepository SessionRepository { get; init; }

    public required ISessionCatalog SessionCatalog { get; init; }

    public required IThumbnailStore ThumbnailStore { get; init; }

    public required BoundedThumbnailCache ThumbnailCache { get; init; }

    public required SessionTitleFormatter TitleFormatter { get; init; }

    public required RetentionSweeper RetentionSweeper { get; init; }

    public required IStartSessionHandler StartSessionHandler { get; init; }

    public required IConsentGate ConsentGate { get; init; }

    public required UnattendedAccessPolicy UnattendedPolicy { get; init; }

    public required ISessionIndicator SessionIndicator { get; init; }

    public required IAuditLog AuditLog { get; init; }

    public required PairingCodeGenerator PairingGenerator { get; init; }

    public required PairingCodeValidator PairingValidator { get; init; }

    public required IFrameSource FrameSource { get; init; }

    public required IInputInjector InputInjector { get; init; }

    public required ISecureChannel SecureChannel { get; init; }

    public required ISignalingClient SignalingClient { get; init; }

    public required TcpPeerTransportNode PeerTransportNode { get; init; }

    public required SessionTelemetryTracker TelemetryTracker { get; init; }

    public required IExtensionHost ExtensionHost { get; init; }

    public required IContributionRegistry Contributions { get; init; }

    public required UserPreferencesStore Preferences { get; init; }

    public required ExtensionCatalogBootstrapper ExtensionBootstrapper { get; init; }

    public required ConsentModalBridge ConsentBridge { get; init; }

    public required TimeProvider TimeProvider { get; init; }
}
