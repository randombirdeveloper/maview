using RemoteDesk.Application;
using RemoteDesk.Capture;
using RemoteDesk.Domain;
using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host.Lifecycle;
using RemoteDesk.Input;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Pairing;
using RemoteDesk.Transport;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class ActiveSessionController
{
    private static readonly ExtensionId ChatExtId = new("remotedesk.chat");
    private static readonly ExtensionId FileExtId = new("remotedesk.filetransfer");
    private readonly DesktopAppServices _services;
    private readonly SessionTransportCoordinator _transport;
    private readonly List<Action> _listeners = [];

    public ActiveSessionController(DesktopAppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _transport = new SessionTransportCoordinator(services);
        CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
        _services.PairingValidator.Issue(CurrentPairingCode);
    }

    public SessionRecord? ActiveSession { get; private set; }

    public ConnectionState CurrentConnectionState { get; private set; } = ConnectionState.Disconnected;

    public LocaleKey? LastErrorKey { get; private set; }

    public string? LastErrorPeerId { get; private set; }

    public (int X, int Y) LastCursorPosition { get; private set; } = (-1, -1);

    public bool IsHighFpsEnabled => _services.Preferences.GetFlag(SettingsKeys.SessionHighFps, false);

    public bool IsChatExtensionActive =>
        _services.ExtensionBootstrapper.GetState(ChatExtId) == ExtensionState.Active;

    public bool IsFileTransferAvailable =>
        _services.ExtensionBootstrapper.GetState(FileExtId) == ExtensionState.Active &&
        _services.Preferences.GetFlag(CommonKeys.OptionFileTransfer, true);

    public PairingCode CurrentPairingCode { get; private set; }

    public void Subscribe(Action onChanged) => _listeners.Add(onChanged);

    public SessionTelemetrySnapshot GetTelemetrySnapshot() => _services.TelemetryTracker.GetSnapshot();

    public PairingCode RotateLocalPairingCode()
    {
        CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
        _services.PairingValidator.Issue(CurrentPairingCode);
        NotifyListeners();
        return CurrentPairingCode;
    }

    public Task<bool> StartOutgoingAsync(
        string peerIdText,
        string? peerNameHint,
        CancellationToken cancellationToken) =>
        StartOutgoingCoreAsync(BuildPeerIdentity(peerIdText, peerNameHint), CurrentPairingCode.Value, cancellationToken);

    public Task<bool> StartOutgoingWithCodeAsync(
        string peerIdText,
        string? pairingCodeInput,
        CancellationToken cancellationToken) =>
        StartOutgoingCoreAsync(BuildPeerIdentity(peerIdText, null), pairingCodeInput, cancellationToken);

    public async Task<bool> StartIncomingSimulationAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is not null)
        {
            await DisconnectActiveAsync(cancellationToken).ConfigureAwait(true);
        }

        var peer = new PeerIdentity(new PeerId("518 209 441"), new PeerName("Workstation-PRO (518 209 441)"));
        var request = new StartSessionRequest(peer, SessionDirection.Incoming, SessionAccessLevel.FullControl)
        {
            PairingCode = CurrentPairingCode.Value
        };
        return await StartCoreAsync(request, cancellationToken).ConfigureAwait(true);
    }

    public async Task<FrameLease> CaptureFrameAsync(CancellationToken cancellationToken)
    {
        var sessionId = ActiveSession?.Id ?? SessionId.CreateNew();
        var lease = await _services.FrameSource.CaptureFrameAsync(sessionId, cancellationToken).ConfigureAwait(true);
        _services.TelemetryTracker.RecordFrame(lease.Memory.Length);
        return lease;
    }

    public bool TryInjectInput(int x, int y, int keyCode)
    {
        if (ActiveSession is null)
        {
            return false;
        }

        var granted = _services.InputInjector.TryInject(ActiveSession.Id, new InputEvent(x, y, keyCode));
        if (granted)
        {
            LastCursorPosition = (x, y);
            _services.TelemetryTracker.RecordPayload(16);
        }

        return granted;
    }

    public SessionAccessLevel GetActiveAccessLevel() =>
        ActiveSession is null
            ? SessionAccessLevel.None
            : _services.ConsentGate.GetGrantedAccess(ActiveSession.Id);

    public async Task ToggleActiveAccessLevelAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var current = _services.ConsentGate.GetGrantedAccess(ActiveSession.Id);
        var next = current == SessionAccessLevel.FullControl
            ? SessionAccessLevel.ViewOnly
            : SessionAccessLevel.FullControl;
        _services.ConsentGate.RegisterSession(ActiveSession.Id, next);
        if (_services.Preferences.GetFlag(SettingsKeys.SecurityAuditLog, true))
        {
            var audit = new AuditEntry(
                _services.TimeProvider.GetUtcNow(),
                AuditAction.PermissionChanged,
                ActiveSession.Peer.Id,
                ActiveSession.Id);
            await _services.AuditLog.WriteAsync(audit, cancellationToken).ConfigureAwait(true);
        }

        NotifyListeners();
    }

    public async Task CaptureSnapshotAsync(CancellationToken cancellationToken)
    {
        await CaptureSnapshotCoreAsync(cancellationToken).ConfigureAwait(true);
        NotifyListeners();
    }

    public Task<string> ExchangeChannelMessageAsync(string message, CancellationToken cancellationToken) =>
        _transport.ExchangeMessageAsync(ActiveSession, message, cancellationToken);

    public async Task DisconnectActiveAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var ending = ActiveSession;
        ActiveSession = null;
        LastCursorPosition = (-1, -1);
        CurrentConnectionState = ConnectionState.Disconnected;
        await FinalizeSessionAsync(ending, cancellationToken).ConfigureAwait(true);
        if (_services.Preferences.GetFlag(SettingsKeys.SecurityRotatePassword, true))
        {
            CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
            _services.PairingValidator.Issue(CurrentPairingCode);
        }

        NotifyListeners();
    }

    private static PeerIdentity BuildPeerIdentity(string peerIdText, string? peerNameHint)
    {
        var cleanId = UserPreferencesStore.NormalizePeerId(peerIdText);
        var resolvedName = string.IsNullOrWhiteSpace(peerNameHint) ? $"Maview-Node ({cleanId})" : peerNameHint;
        return new PeerIdentity(new PeerId(cleanId), new PeerName(resolvedName));
    }

    private async Task<bool> StartOutgoingCoreAsync(
        PeerIdentity peer,
        string? pairingCodeInput,
        CancellationToken cancellationToken)
    {
        var matchedLocal = string.Equals(
            PairingCodeParser.Normalize(pairingCodeInput),
            CurrentPairingCode.Value,
            StringComparison.Ordinal);
        if (ActiveSession is not null)
        {
            await DisconnectActiveAsync(cancellationToken).ConfigureAwait(true);
        }

        var access = _services.Preferences.GetFlag(CommonKeys.OptionFullControl, true)
            ? SessionAccessLevel.FullControl
            : SessionAccessLevel.ViewOnly;
        var request = new StartSessionRequest(peer, SessionDirection.Outgoing, access)
        {
            PairingCode = matchedLocal ? CurrentPairingCode.Value : pairingCodeInput
        };
        return await StartCoreAsync(request, cancellationToken).ConfigureAwait(true);
    }

    private async Task<bool> StartCoreAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        LastErrorKey = null;
        LastErrorPeerId = null;
        CurrentConnectionState = ConnectionState.Handshaking;
        try
        {
            await EstablishSessionAsync(request, cancellationToken).ConfigureAwait(true);
            return true;
        }
        catch (ConsentDeniedException ex)
        {
            _services.PairingValidator.Issue(CurrentPairingCode);
            RecordConnectionError(ex.MessageKey, request.Peer.Id.Value);
            return false;
        }
        catch (RemoteDeskException ex)
        {
            RecordConnectionError(ex.MessageKey, request.Peer.Id.Value);
            return false;
        }
    }

    private async Task EstablishSessionAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        if (!_services.PairingValidator.IsLockedOut && _services.PairingValidator.ActiveCode is null)
        {
            _services.PairingValidator.Issue(CurrentPairingCode);
        }

        ActiveSession = await _services.StartSessionHandler.HandleAsync(request, cancellationToken).ConfigureAwait(true);
        await _transport.EstablishEncryptedLinkAsync(request.Peer.Id, cancellationToken).ConfigureAwait(true);
        _services.PairingValidator.Issue(CurrentPairingCode);
        LastCursorPosition = (SimulatedDesktopFrameSource.DefaultWidth / 2, SimulatedDesktopFrameSource.DefaultHeight / 2);
        CurrentConnectionState = ConnectionState.Connected;
        if (_services.Preferences.GetFlag(CommonKeys.OptionCaptureThumbnail, true))
        {
            await CaptureSnapshotCoreAsync(cancellationToken).ConfigureAwait(true);
        }

        NotifyListeners();
    }

    private async Task CaptureSnapshotCoreAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is null)
        {
            return;
        }

        using var lease = await _services.FrameSource.CaptureFrameAsync(ActiveSession.Id, cancellationToken).ConfigureAwait(true);
        var thumb = await _services.ThumbnailStore.SaveAsync(ActiveSession.Id, lease.Memory, cancellationToken).ConfigureAwait(true);
        _services.ThumbnailCache.CacheThumbnail(ActiveSession.Id, lease.Memory.Length);
        ActiveSession.AttachThumbnail(thumb);
        await _services.SessionRepository.SaveAsync(ActiveSession, cancellationToken).ConfigureAwait(true);
    }

    private void RecordConnectionError(LocaleKey errorKey, string peerId)
    {
        CurrentConnectionState = ConnectionState.Faulted;
        LastErrorKey = errorKey;
        LastErrorPeerId = peerId;
        NotifyListeners();
    }

    private async Task FinalizeSessionAsync(SessionRecord session, CancellationToken cancellationToken)
    {
        var now = _services.TimeProvider.GetUtcNow();
        session.End(now);
        _services.ConsentGate.Revoke(session.Id);
        _services.SessionIndicator.Deactivate(session.Id);
        await _services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
        if (_services.Preferences.GetFlag(SettingsKeys.SecurityAuditLog, true))
        {
            var endAudit = new AuditEntry(now, AuditAction.SessionEnded, session.Peer.Id, session.Id);
            await _services.AuditLog.WriteAsync(endAudit, cancellationToken).ConfigureAwait(true);
        }
    }

    private void NotifyListeners()
    {
        foreach (var listener in _listeners)
        {
            listener();
        }
    }
}
