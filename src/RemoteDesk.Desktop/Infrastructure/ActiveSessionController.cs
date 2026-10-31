using System.Text;
using RemoteDesk.Application;
using RemoteDesk.Capture;
using RemoteDesk.Domain;
using RemoteDesk.Input;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Pairing;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class ActiveSessionController
{
    private readonly DesktopAppServices _services;
    private readonly List<Action> _listeners = [];

    public ActiveSessionController(DesktopAppServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        _services = services;
        RotateLocalPairingCode();
    }

    public SessionRecord? ActiveSession { get; private set; }

    public PairingCode CurrentPairingCode { get; private set; } = new("841920", DateTimeOffset.UtcNow.AddMinutes(5));

    public void Subscribe(Action onChanged) => _listeners.Add(onChanged);

    public PairingCode RotateLocalPairingCode()
    {
        CurrentPairingCode = _services.PairingGenerator.Generate(TimeSpan.FromMinutes(5));
        _services.PairingValidator.Issue(CurrentPairingCode);
        return CurrentPairingCode;
    }

    public async Task<bool> StartOutgoingAsync(
        string peerIdText,
        string? peerNameHint,
        CancellationToken cancellationToken)
    {
        if (ActiveSession is not null)
        {
            await DisconnectActiveAsync(cancellationToken).ConfigureAwait(true);
        }

        var cleanId = UserPreferencesStore.NormalizePeerId(peerIdText);
        var resolvedName = string.IsNullOrWhiteSpace(peerNameHint) ? $"Maview-Node ({cleanId})" : peerNameHint;
        var peer = new PeerIdentity(new PeerId(cleanId), new PeerName(resolvedName));
        var access = _services.Preferences.GetFlag(CommonKeys.OptionFullControl, true)
            ? SessionAccessLevel.FullControl
            : SessionAccessLevel.ViewOnly;
        return await StartCoreAsync(new StartSessionRequest(peer, SessionDirection.Outgoing, access), cancellationToken)
            .ConfigureAwait(true);
    }

    public async Task<bool> StartIncomingSimulationAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is not null)
        {
            await DisconnectActiveAsync(cancellationToken).ConfigureAwait(true);
        }

        var peer = new PeerIdentity(new PeerId("482 910 337"), new PeerName("Workstation-PRO (482 910 337)"));
        var request = new StartSessionRequest(peer, SessionDirection.Incoming, SessionAccessLevel.FullControl);
        return await StartCoreAsync(request, cancellationToken).ConfigureAwait(true);
    }

    public Task<FrameLease> CaptureFrameAsync(CancellationToken cancellationToken)
    {
        var sessionId = ActiveSession?.Id ?? SessionId.CreateNew();
        return _services.FrameSource.CaptureFrameAsync(sessionId, cancellationToken);
    }

    public bool TryInjectInput(int x, int y, int keyCode) =>
        ActiveSession is not null &&
        _services.InputInjector.TryInject(ActiveSession.Id, new InputEvent(x, y, keyCode));

    public SessionAccessLevel GetActiveAccessLevel() =>
        ActiveSession is null
            ? SessionAccessLevel.None
            : _services.ConsentGate.GetGrantedAccess(ActiveSession.Id);

    public void ToggleActiveAccessLevel()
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
        NotifyListeners();
    }

    public async Task CaptureSnapshotAsync(CancellationToken cancellationToken)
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
        NotifyListeners();
    }

    public async Task<string> ExchangeChannelMessageAsync(string message, CancellationToken cancellationToken)
    {
        var payload = Encoding.UTF8.GetBytes(message);
        await _services.SecureChannel.SendAsync(payload, cancellationToken).ConfigureAwait(true);
        var echoed = await _services.SecureChannel.ReceiveAsync(cancellationToken).ConfigureAwait(true);
        return Encoding.UTF8.GetString(echoed.Span);
    }

    public async Task DisconnectActiveAsync(CancellationToken cancellationToken)
    {
        if (ActiveSession is null)
        {
            return;
        }

        var ending = ActiveSession;
        ActiveSession = null;
        await FinalizeSessionAsync(ending, cancellationToken).ConfigureAwait(true);
        if (_services.Preferences.GetFlag(SettingsKeys.SecurityRotatePassword, true))
        {
            RotateLocalPairingCode();
        }

        NotifyListeners();
    }

    private async Task<bool> StartCoreAsync(StartSessionRequest request, CancellationToken cancellationToken)
    {
        try
        {
            ActiveSession = await _services.StartSessionHandler.HandleAsync(request, cancellationToken).ConfigureAwait(true);
            if (_services.Preferences.GetFlag(CommonKeys.OptionCaptureThumbnail, true))
            {
                await CaptureSnapshotAsync(cancellationToken).ConfigureAwait(true);
            }

            NotifyListeners();
            return true;
        }
        catch (ConsentDeniedException)
        {
            NotifyListeners();
            return false;
        }
    }

    private async Task FinalizeSessionAsync(SessionRecord session, CancellationToken cancellationToken)
    {
        var now = _services.TimeProvider.GetUtcNow();
        session.End(now);
        _services.ConsentGate.Revoke(session.Id);
        _services.SessionIndicator.Deactivate(session.Id);
        await _services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
        var endAudit = new AuditEntry(now, AuditAction.SessionEnded, session.Peer.Id, session.Id);
        await _services.AuditLog.WriteAsync(endAudit, cancellationToken).ConfigureAwait(true);
    }

    private void NotifyListeners()
    {
        foreach (var listener in _listeners)
        {
            listener();
        }
    }
}
