using System.Text;
using RemoteDesk.Domain;
using RemoteDesk.Security.Audit;
using RemoteDesk.Transport;
using RemoteDesk.Transport.Codecs;
using RemoteDesk.Transport.Streams;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SessionTransportCoordinator(DesktopAppServices services)
{
    private int _packetSequence;

    public async Task EstablishEncryptedLinkAsync(PeerId targetPeerId, CancellationToken cancellationToken)
    {
        var endpoint = services.PeerTransportNode.Endpoint.ToString();
        await services.SignalingClient.RegisterPeerAsync(services.UnattendedPolicy.LocalPeerId, endpoint, cancellationToken).ConfigureAwait(true);
        await services.SignalingClient.RegisterPeerAsync(targetPeerId, endpoint, cancellationToken).ConfigureAwait(true);
        var offer = new SignalingMessage("OFFER", services.UnattendedPolicy.LocalPeerId, targetPeerId) { Payload = "ECDH-P256" };
        await services.SignalingClient.SendSignalAsync(offer, cancellationToken).ConfigureAwait(true);
        _ = await services.SignalingClient.ReceiveSignalAsync(cancellationToken).ConfigureAwait(true);
        var resolved = await services.SignalingClient.ResolvePeerEndpointAsync(targetPeerId, cancellationToken).ConfigureAwait(true);
        await using var viewerChannel = await services.PeerTransportNode.DialEncryptedAsync(cancellationToken).ConfigureAwait(true);
        await using var hostChannel = await services.PeerTransportNode.AcceptEncryptedAsync(cancellationToken).ConfigureAwait(true);
        services.TelemetryTracker.Reset();
        services.TelemetryTracker.SetRouteMode(
            string.IsNullOrEmpty(resolved) ? TransportRouteMode.SignalingRelay : TransportRouteMode.DirectPeerTls);
    }

    public async Task<string> ExchangeMessageAsync(
        SessionRecord? activeSession,
        string message,
        CancellationToken cancellationToken)
    {
        var kind = message.StartsWith("FILE:", StringComparison.Ordinal)
            ? TransportPacketKind.FileChunk
            : TransportPacketKind.ChatMessage;
        var seq = Interlocked.Increment(ref _packetSequence);
        var frame = PacketFrameCodec.Encode(new TransportPacket(kind, seq, Encoding.UTF8.GetBytes(message)));
        var echoedFrame = await RoundTripFrameAsync(frame, cancellationToken).ConfigureAwait(true);
        services.TelemetryTracker.RecordPayload(frame.Length + echoedFrame.Length);
        await AuditTransferIfNeededAsync(activeSession, kind, cancellationToken).ConfigureAwait(true);
        var decoded = PacketFrameCodec.Decode(echoedFrame);
        return Encoding.UTF8.GetString(decoded.Payload.Span);
    }

    private async Task<ReadOnlyMemory<byte>> RoundTripFrameAsync(
        ReadOnlyMemory<byte> frame,
        CancellationToken cancellationToken)
    {
        await using var viewerChannel = await services.PeerTransportNode.DialEncryptedAsync(cancellationToken).ConfigureAwait(true);
        await using var hostChannel = await services.PeerTransportNode.AcceptEncryptedAsync(cancellationToken).ConfigureAwait(true);
        await viewerChannel.SendAsync(frame, cancellationToken).ConfigureAwait(true);
        var receivedOnHost = await hostChannel.ReceiveAsync(cancellationToken).ConfigureAwait(true);
        await hostChannel.SendAsync(receivedOnHost, cancellationToken).ConfigureAwait(true);
        return await viewerChannel.ReceiveAsync(cancellationToken).ConfigureAwait(true);
    }

    private Task AuditTransferIfNeededAsync(
        SessionRecord? activeSession,
        TransportPacketKind kind,
        CancellationToken cancellationToken)
    {
        if (kind != TransportPacketKind.FileChunk || activeSession is null)
        {
            return Task.CompletedTask;
        }

        if (!services.Preferences.GetFlag(RemoteDesk.Localization.Keys.SettingsKeys.SecurityAuditLog, true))
        {
            return Task.CompletedTask;
        }

        var entry = new AuditEntry(
            services.TimeProvider.GetUtcNow(),
            AuditAction.FileTransferred,
            activeSession.Peer.Id,
            activeSession.Id);
        return services.AuditLog.WriteAsync(entry, cancellationToken);
    }
}
