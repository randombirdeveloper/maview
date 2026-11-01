using System.Text;
using RemoteDesk.Domain;
using RemoteDesk.Input;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Audit;
using RemoteDesk.Transport;
using RemoteDesk.Transport.Codecs;
using RemoteDesk.Transport.Streams;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SessionTransportCoordinator(DesktopAppServices services)
{
    private ISecureChannel? _viewerChannel;
    private ISecureChannel? _hostChannel;
    private int _packetSequence;

    public bool HasActiveChannel => _viewerChannel is not null && _hostChannel is not null;

    public async Task EstablishEncryptedLinkAsync(PeerId targetPeerId, CancellationToken cancellationToken)
    {
        await CloseEncryptedLinkAsync().ConfigureAwait(true);
        var endpoint = services.PeerTransportNode.Endpoint.ToString();
        await services.SignalingClient.RegisterPeerAsync(services.UnattendedPolicy.LocalPeerId, endpoint, cancellationToken).ConfigureAwait(true);
        await services.SignalingClient.RegisterPeerAsync(targetPeerId, endpoint, cancellationToken).ConfigureAwait(true);
        var offer = new SignalingMessage("OFFER", services.UnattendedPolicy.LocalPeerId, targetPeerId) { Payload = "ECDH-P256" };
        await services.SignalingClient.SendSignalAsync(offer, cancellationToken).ConfigureAwait(true);
        _ = await services.SignalingClient.ReceiveSignalAsync(cancellationToken).ConfigureAwait(true);
        var resolved = await services.SignalingClient.ResolvePeerEndpointAsync(targetPeerId, cancellationToken).ConfigureAwait(true);
        _viewerChannel = await services.PeerTransportNode.DialEncryptedAsync(cancellationToken).ConfigureAwait(true);
        _hostChannel = await services.PeerTransportNode.AcceptEncryptedAsync(cancellationToken).ConfigureAwait(true);
        services.TelemetryTracker.Reset();
        services.TelemetryTracker.SetRouteMode(
            string.IsNullOrEmpty(resolved) ? TransportRouteMode.SignalingRelay : TransportRouteMode.DirectPeerTls);
    }

    public async Task CloseEncryptedLinkAsync()
    {
        var viewer = _viewerChannel;
        var host = _hostChannel;
        _viewerChannel = null;
        _hostChannel = null;
        if (viewer is not null)
        {
            await viewer.DisposeAsync().ConfigureAwait(true);
        }

        if (host is not null)
        {
            await host.DisposeAsync().ConfigureAwait(true);
        }
    }

    public async Task<string> ExchangeMessageAsync(
        SessionRecord? activeSession,
        string message,
        CancellationToken cancellationToken)
    {
        var kind = ResolvePacketKind(message);
        var seq = Interlocked.Increment(ref _packetSequence);
        var frame = PacketFrameCodec.Encode(new TransportPacket(kind, seq, Encoding.UTF8.GetBytes(message)));
        var echoedFrame = await RoundTripFrameAsync(frame, cancellationToken).ConfigureAwait(true);
        services.TelemetryTracker.RecordPayload(frame.Length + echoedFrame.Length);
        await AuditTransferIfNeededAsync(activeSession, message, cancellationToken).ConfigureAwait(true);
        var decoded = PacketFrameCodec.Decode(echoedFrame);
        return Encoding.UTF8.GetString(decoded.Payload.Span);
    }

    public async Task SendInputEventAsync(
        InputEvent inputEvent,
        CancellationToken cancellationToken)
    {
        if (_viewerChannel is null || _hostChannel is null) { return; }
        var encoded = InputEventCodec.Encode(inputEvent);
        var seq = Interlocked.Increment(ref _packetSequence);
        var frame = PacketFrameCodec.Encode(new TransportPacket(TransportPacketKind.InputEvent, seq, encoded));
        await _viewerChannel.SendAsync(frame, cancellationToken).ConfigureAwait(true);
        var hostReceived = await _hostChannel.ReceiveAsync(cancellationToken).ConfigureAwait(true);
        var decoded = PacketFrameCodec.Decode(hostReceived);
        if (decoded.Kind == TransportPacketKind.InputEvent)
        {
            var receivedEvent = InputEventCodec.Decode(decoded.Payload.Span);
            var sessionId = services.SessionIndicator.ActiveSessionId ?? SessionId.CreateNew();
            _ = services.InputInjector.TryInject(sessionId, receivedEvent);
            services.TelemetryTracker.RecordPayload(frame.Length);
        }
    }

    public async Task SendSpecialActionAsync(
        SpecialKeyAction action,
        CancellationToken cancellationToken)
    {
        if (_viewerChannel is null || _hostChannel is null) { return; }
        var seq = Interlocked.Increment(ref _packetSequence);
        var frame = PacketFrameCodec.Encode(new TransportPacket(TransportPacketKind.ControlState, seq, new byte[] { (byte)action }));
        await _viewerChannel.SendAsync(frame, cancellationToken).ConfigureAwait(true);
        var hostReceived = await _hostChannel.ReceiveAsync(cancellationToken).ConfigureAwait(true);
        var decoded = PacketFrameCodec.Decode(hostReceived);
        if (decoded.Kind == TransportPacketKind.ControlState && decoded.Payload.Length > 0)
        {
            var receivedAction = (SpecialKeyAction)decoded.Payload.Span[0];
            var sessionId = services.SessionIndicator.ActiveSessionId ?? SessionId.CreateNew();
            _ = services.InputInjector.TryInjectSpecialAction(sessionId, receivedAction);
        }
    }

    public async Task SendCursorStateAsync(
        RemoteCursorState cursorState,
        CancellationToken cancellationToken)
    {
        if (_viewerChannel is null || _hostChannel is null) { return; }
        var encoded = CursorStateCodec.Encode(cursorState);
        var seq = Interlocked.Increment(ref _packetSequence);
        var frame = PacketFrameCodec.Encode(new TransportPacket(TransportPacketKind.CursorState, seq, encoded));
        await _viewerChannel.SendAsync(frame, cancellationToken).ConfigureAwait(true);
    }

    private static TransportPacketKind ResolvePacketKind(string message)
    {
        if (message.StartsWith("FILE:", StringComparison.Ordinal))
        {
            return TransportPacketKind.FileChunk;
        }

        var isControl = message.StartsWith("CLIP:", StringComparison.Ordinal) ||
                        message.StartsWith("LOCK:", StringComparison.Ordinal);
        return isControl ? TransportPacketKind.ControlState : TransportPacketKind.ChatMessage;
    }

    private async Task<ReadOnlyMemory<byte>> RoundTripFrameAsync(
        ReadOnlyMemory<byte> frame,
        CancellationToken cancellationToken)
    {
        if (_viewerChannel is { } activeViewer && _hostChannel is { } activeHost)
        {
            return await SendAndEchoAsync((activeViewer, activeHost), frame, cancellationToken).ConfigureAwait(true);
        }

        await using var viewerChannel = await services.PeerTransportNode.DialEncryptedAsync(cancellationToken).ConfigureAwait(true);
        await using var hostChannel = await services.PeerTransportNode.AcceptEncryptedAsync(cancellationToken).ConfigureAwait(true);
        return await SendAndEchoAsync((viewerChannel, hostChannel), frame, cancellationToken).ConfigureAwait(true);
    }

    private static async Task<ReadOnlyMemory<byte>> SendAndEchoAsync(
        (ISecureChannel Viewer, ISecureChannel Host) channels,
        ReadOnlyMemory<byte> frame,
        CancellationToken cancellationToken)
    {
        await channels.Viewer.SendAsync(frame, cancellationToken).ConfigureAwait(true);
        var receivedOnHost = await channels.Host.ReceiveAsync(cancellationToken).ConfigureAwait(true);
        await channels.Host.SendAsync(receivedOnHost, cancellationToken).ConfigureAwait(true);
        return await channels.Viewer.ReceiveAsync(cancellationToken).ConfigureAwait(true);
    }

    private Task AuditTransferIfNeededAsync(
        SessionRecord? activeSession,
        string message,
        CancellationToken cancellationToken)
    {
        if (activeSession is null || !services.Preferences.GetFlag(SettingsKeys.SecurityAuditLog, true))
        {
            return Task.CompletedTask;
        }

        var action = ResolveTransferAuditAction(message);
        if (action is null)
        {
            return Task.CompletedTask;
        }

        var entry = new AuditEntry(
            services.TimeProvider.GetUtcNow(),
            action.Value,
            activeSession.Peer.Id,
            activeSession.Id);
        return services.AuditLog.WriteAsync(entry, cancellationToken);
    }

    private static AuditAction? ResolveTransferAuditAction(string message)
    {
        if (message.StartsWith("FILE:", StringComparison.Ordinal))
        {
            return AuditAction.FileTransferred;
        }

        if (message.StartsWith("CLIP:", StringComparison.Ordinal))
        {
            return AuditAction.ClipboardSynchronized;
        }

        return message.StartsWith("LOCK:", StringComparison.Ordinal) ? AuditAction.PermissionChanged : null;
    }
}
