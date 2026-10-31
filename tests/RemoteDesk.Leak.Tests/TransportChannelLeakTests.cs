using System.Text;
using RemoteDesk.Domain;
using RemoteDesk.Transport;
using RemoteDesk.Transport.Codecs;
using RemoteDesk.Transport.Streams;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class TransportChannelLeakTests
{
    [Fact]
    public async Task DialAndAcceptEncryptedAsync_TcpPeerTransportNode_EstablishesEcdhAesGcmSessionAndRoundTripsFramedPackets()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var hostNode = new TcpPeerTransportNode();
        await using var viewerChannel = await hostNode.DialEncryptedAsync(ct);
        await using var hostChannel = await hostNode.AcceptEncryptedAsync(ct);

        var outgoingPacket = new TransportPacket(
            TransportPacketKind.ChatMessage,
            SequenceNumber: 7,
            Encoding.UTF8.GetBytes("Encrypted-Hello-P2P"));
        var encoded = PacketFrameCodec.Encode(outgoingPacket);

        await viewerChannel.SendAsync(encoded, ct);
        var receivedBytes = await hostChannel.ReceiveAsync(ct);
        var decoded = PacketFrameCodec.Decode(receivedBytes);

        decoded.Kind.ShouldBe(TransportPacketKind.ChatMessage);
        decoded.SequenceNumber.ShouldBe(7);
        Encoding.UTF8.GetString(decoded.Payload.Span).ShouldBe("Encrypted-Hello-P2P");
    }

    [Fact]
    public async Task RegisterAndResolvePeerAsync_SignalingClient_ResolvesEndpointAndRoutesSignals()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var signaling = new SignalingClient();
        var hostId = new PeerId("482 910 337");
        var viewerId = new PeerId("739 104 825");

        await signaling.RegisterPeerAsync(hostId, "127.0.0.1:49210", ct);
        var resolved = await signaling.ResolvePeerEndpointAsync(hostId, ct);
        await signaling.SendSignalAsync(new SignalingMessage("OFFER", viewerId, hostId) { Payload = "ECDH-KEY" }, ct);
        var received = await signaling.ReceiveSignalAsync(ct);

        resolved.ShouldBe("127.0.0.1:49210");
        received.Kind.ShouldBe("OFFER");
        received.SourcePeer.ShouldBe(viewerId);
        received.Payload.ShouldBe("ECDH-KEY");
    }
}
