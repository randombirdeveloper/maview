using RemoteDesk.Domain;

namespace RemoteDesk.Transport;

public interface ISignalingClient : IAsyncDisposable
{
    ConnectionState State { get; }

    ValueTask RegisterPeerAsync(PeerId localPeerId, string endpointAddress, CancellationToken cancellationToken);

    ValueTask<string?> ResolvePeerEndpointAsync(PeerId targetPeerId, CancellationToken cancellationToken);

    ValueTask SendSignalAsync(SignalingMessage message, CancellationToken cancellationToken);

    ValueTask<SignalingMessage> ReceiveSignalAsync(CancellationToken cancellationToken);
}
