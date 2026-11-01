using System.Diagnostics;
using RemoteDesk.Application;
using RemoteDesk.Capture;
using RemoteDesk.Domain;
using RemoteDesk.Extensions.Abstractions;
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
    private readonly SessionActionCoordinator _actions;
    private readonly SessionLifecycleCoordinator _lifecycle;
    private readonly List<Action> _listeners = [];

    public ActiveSessionController(DesktopAppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        _transport = new SessionTransportCoordinator(services);
        _actions = new SessionActionCoordinator(services, _transport);
        _lifecycle = new SessionLifecycleCoordinator(services, _transport);
        CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
        _services.PairingValidator.Issue(CurrentPairingCode);
        _services.Preferences.Subscribe(SyncActiveAccessFromPreferences);
    }

    public PeerId LocalPeerId => _services.UnattendedPolicy.LocalPeerId;
    public SessionRecord? ActiveSession { get; private set; }
    public ConnectionState CurrentConnectionState { get; private set; } = ConnectionState.Disconnected;
    public LocaleKey? LastErrorKey { get; private set; }
    public string? LastErrorPeerId { get; private set; }
    public (int X, int Y) LastCursorPosition { get; private set; } = (-1, -1);
    public RemoteCursorState LastRemoteCursor { get; private set; } = RemoteCursorState.DefaultArrow(0, 0);
    public CaptureResolutionProfile CurrentResolutionProfile { get; set; } = CaptureResolutionProfile.Auto;
    public bool IsOriginalScaleEnabled => _services.Preferences.GetFlag(CommonKeys.LiveScaleOriginal, false);
    public bool IsHighFpsEnabled => _services.Preferences.GetFlag(SettingsKeys.SessionHighFps, false);
    public bool IsHardwareAccelerationEnabled => _services.Preferences.GetFlag(SettingsKeys.SessionHardwareAccel, true);
    public bool IsAdaptiveBitrateEnabled => _services.Preferences.GetFlag(SettingsKeys.SessionAdaptiveBitrate, true);
    public bool IsPreventSleepActive { get; private set; }
    public bool WasLockedOnLastDisconnect => _lifecycle.WasLockedOnLastDisconnect;
    public bool IsChatExtensionActive =>
        _services.ExtensionBootstrapper.HasActivePanel(ChatExtId) &&
        _services.ExtensionBootstrapper.HasActiveChannel(ChatExtId);
    public bool IsFileTransferAvailable =>
        _services.ExtensionBootstrapper.HasActiveChannel(FileExtId) &&
        _services.ExtensionBootstrapper.HasActiveMenu(FileExtId) &&
        _services.Preferences.GetFlag(CommonKeys.OptionFileTransfer, true);
    public bool IsClipboardSyncAvailable => _services.Preferences.GetFlag(CommonKeys.OptionClipboardSync, true);
    public bool IsWindowDragActive => _services.InputInjector.IsWindowDragActive;
    public PairingCode CurrentPairingCode { get; private set; }

    public void Subscribe(Action onChanged) => _listeners.Add(onChanged);

    public void AttachHostWindow(IntPtr windowHandle)
    {
        _services.InputInjector.AttachExcludedWindow(windowHandle);
        _services.FrameSource.AttachExcludedWindow(windowHandle);
    }

    public int GetFrameIntervalMilliseconds() => IsHighFpsEnabled ? 28 : (IsAdaptiveBitrateEnabled ? 35 : 65);
    public SessionTelemetrySnapshot GetTelemetrySnapshot() => _services.TelemetryTracker.GetSnapshot();

    public FrameGeometry GetCurrentLiveGeometry()
    {
        var (sw, sh) = DesktopScreenFrameSource.GetScreenDimensions();
        return FrameGeometry.Resolve(CurrentResolutionProfile, sw, sh);
    }

    public void SetResolutionProfile(CaptureResolutionProfile profile)
    {
        CurrentResolutionProfile = profile;
        NotifyListeners();
    }

    public void ToggleScaleMode()
    {
        _services.Preferences.SetFlag(CommonKeys.LiveScaleOriginal, !IsOriginalScaleEnabled);
        NotifyListeners();
    }

    public PairingCode RotateLocalPairingCode()
    {
        CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
        _services.PairingValidator.Issue(CurrentPairingCode);
        NotifyListeners();
        return CurrentPairingCode;
    }

    public Task<bool> StartOutgoingAsync(string peerIdText, string? peerNameHint, CancellationToken cancellationToken) =>
        StartOutgoingCoreAsync(PeerIdentityResolver.Resolve(peerIdText, peerNameHint), CurrentPairingCode.Value, cancellationToken);

    public Task<bool> StartOutgoingWithCodeAsync(string peerIdText, string? pairingCodeInput, CancellationToken cancellationToken) =>
        StartOutgoingCoreAsync(PeerIdentityResolver.Resolve(peerIdText, null), pairingCodeInput, cancellationToken);

    public async Task<FrameLease> CaptureFrameAsync(CancellationToken cancellationToken)
    {
        var lease = await _services.FrameSource.CaptureFrameAsync(ActiveSession?.Id ?? SessionId.CreateNew(), cancellationToken).ConfigureAwait(true);
        _services.TelemetryTracker.RecordFrame(lease.Memory.Length);
        return lease;
    }

    public async Task<FrameLease> CaptureLiveFrameAsync(CancellationToken cancellationToken)
    {
        var geom = GetCurrentLiveGeometry();
        var sw = Stopwatch.StartNew();
        var lease = await _services.FrameSource.CaptureLiveFrameAsync(ActiveSession?.Id ?? SessionId.CreateNew(), geom, cancellationToken).ConfigureAwait(true);
        sw.Stop();
        LastRemoteCursor = _services.InputInjector.CaptureCursorState();
        _services.TelemetryTracker.RecordFrame(lease.Memory.Length);
        _services.TelemetryTracker.RecordTiming((int)sw.ElapsedMilliseconds, 0);
        _services.TelemetryTracker.RecordResolution(geom.Width, geom.Height);
        return lease;
    }

    public bool TryInjectInput(int x, int y, int keyCode) => TryInjectEvent(new InputEvent(x, y, keyCode));

    public bool TryInjectPointer((int X, int Y) pos, InputActionKind actionKind, int wheelDelta = 0)
    {
        var geom = GetCurrentLiveGeometry();
        return TryInjectEvent(new InputEvent(pos.X, pos.Y, (int)actionKind)
        {
            ActionKind = actionKind,
            WheelDelta = wheelDelta,
            ViewportWidth = geom.Width,
            ViewportHeight = geom.Height
        });
    }

    public bool TryInjectKey(int keyCode, bool isKeyDown, (int CharCode, bool Shift, bool Ctrl) keyMeta = default)
    {
        var geom = GetCurrentLiveGeometry();
        return TryInjectEvent(new InputEvent(LastCursorPosition.X, LastCursorPosition.Y, keyCode)
        {
            ActionKind = isKeyDown ? InputActionKind.KeyDown : InputActionKind.KeyUp,
            CharacterCode = keyMeta.CharCode,
            IsShiftDown = keyMeta.Shift,
            IsControlDown = keyMeta.Ctrl,
            ViewportWidth = geom.Width,
            ViewportHeight = geom.Height
        });
    }

    public Task<bool> ExecuteSpecialActionAsync(SpecialKeyAction action, CancellationToken cancellationToken) =>
        _actions.ExecuteSpecialActionAsync(ActiveSession, action, cancellationToken);

    private bool TryInjectEvent(InputEvent inputEvent)
    {
        if (ActiveSession is null || !_services.InputInjector.TryInject(ActiveSession.Id, inputEvent))
        {
            return false;
        }

        if (_transport.HasActiveChannel)
        {
            _ = _transport.SendInputEventAsync(inputEvent, CancellationToken.None);
        }

        LastCursorPosition = (inputEvent.X, inputEvent.Y);
        _services.TelemetryTracker.RecordPayload(16);
        return true;
    }

    public SessionAccessLevel GetActiveAccessLevel() =>
        ActiveSession is null ? SessionAccessLevel.None : _services.ConsentGate.GetGrantedAccess(ActiveSession.Id);

    public async Task ToggleActiveAccessLevelAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is null) { return; }
        var next = GetActiveAccessLevel() == SessionAccessLevel.FullControl ? SessionAccessLevel.ViewOnly : SessionAccessLevel.FullControl;
        _services.ConsentGate.RegisterSession(ActiveSession.Id, next);
        _services.Preferences.SetFlag(CommonKeys.OptionFullControl, next == SessionAccessLevel.FullControl);
        await WriteAuditAsync(AuditAction.PermissionChanged, ActiveSession, next, cancellationToken).ConfigureAwait(true);
        NotifyListeners();
    }

    public async Task CaptureSnapshotAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is not null)
        {
            await _lifecycle.CaptureSnapshotCoreAsync(ActiveSession, cancellationToken).ConfigureAwait(true);
            NotifyListeners();
        }
    }

    public Task<string> ExchangeChannelMessageAsync(string message, CancellationToken cancellationToken) =>
        _actions.ExchangeMessageAsync(ActiveSession, message, cancellationToken);

    public Task<string> SyncClipboardAsync(string clipboardText, CancellationToken cancellationToken) =>
        _actions.SyncClipboardAsync(ActiveSession, clipboardText, cancellationToken);

    public async Task DisconnectActiveAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is null) { return; }
        await _lifecycle.CaptureSnapshotIfEnabledAsync(ActiveSession, cancellationToken).ConfigureAwait(true);
        var ending = ActiveSession;
        ActiveSession = null;
        LastCursorPosition = (-1, -1);
        CurrentConnectionState = ConnectionState.Disconnected;
        SyncPowerState();
        await _lifecycle.FinalizeSessionAsync(ending, cancellationToken).ConfigureAwait(true);
        RotatePasswordIfConfigured();
        NotifyListeners();
    }

    private void RotatePasswordIfConfigured()
    {
        if (!_services.Preferences.GetFlag(SettingsKeys.SecurityRotatePassword, true)) { return; }
        CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
        _services.PairingValidator.Issue(CurrentPairingCode);
    }

    private void SyncActiveAccessFromPreferences()
    {
        SyncPowerState();
        if (ActiveSession is null) { return; }
        var desired = _services.Preferences.GetFlag(CommonKeys.OptionFullControl, true) ? SessionAccessLevel.FullControl : SessionAccessLevel.ViewOnly;
        if (_services.ConsentGate.GetGrantedAccess(ActiveSession.Id) != desired)
        {
            _services.ConsentGate.RegisterSession(ActiveSession.Id, desired);
        }
    }

    private void SyncPowerState()
    {
        var isActive = ActiveSession is not null;
        IsPreventSleepActive = SystemPowerGuard.ApplyExecutionState(isActive && _services.Preferences.GetFlag(SettingsKeys.SystemPreventSleep, true));
    }

    private async Task<bool> StartOutgoingCoreAsync(PeerIdentity peer, string? pairingCodeInput, CancellationToken cancellationToken)
    {
        var matchedLocal = string.Equals(PairingCodeParser.Normalize(pairingCodeInput), CurrentPairingCode.Value, StringComparison.Ordinal);
        await DisconnectActiveAsync(cancellationToken).ConfigureAwait(true);
        var access = _services.Preferences.GetFlag(CommonKeys.OptionFullControl, true) ? SessionAccessLevel.FullControl : SessionAccessLevel.ViewOnly;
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
            ActiveSession = await _lifecycle.EstablishSessionAsync(request, CurrentPairingCode, cancellationToken).ConfigureAwait(true);
            var geom = GetCurrentLiveGeometry();
            LastCursorPosition = (geom.Width / 2, geom.Height / 2);
            CurrentConnectionState = ConnectionState.Connected;
            SyncPowerState();
            NotifyListeners();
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

    private void RecordConnectionError(LocaleKey errorKey, string peerId)
    {
        CurrentConnectionState = ConnectionState.Faulted;
        LastErrorKey = errorKey;
        LastErrorPeerId = peerId;
        NotifyListeners();
    }

    private Task WriteAuditAsync(AuditAction action, SessionRecord session, SessionAccessLevel? access, CancellationToken cancellationToken)
    {
        var entry = new AuditEntry(_services.TimeProvider.GetUtcNow(), action, session.Peer.Id, session.Id, access);
        return _services.AuditLog.WriteAsync(entry, CancellationToken.None);
    }

    private void NotifyListeners() => _listeners.ForEach(listener => listener());
}
