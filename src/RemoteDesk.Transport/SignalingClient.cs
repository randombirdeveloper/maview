using System.Collections.Concurrent;
using System.Threading.Channels;
using RemoteDesk.Domain;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Transport;

internal sealed class SignalingClient : AsyncDisposableBase, ISignalingClient
{
    private readonly ConcurrentDictionary<string, string> _peerEndpoints = new(StringComparer.Ordinal);
    private readonly Channel<SignalingMessage> _signals = Channel.CreateBounded<SignalingMessage>(new BoundedChannelOptions(64)
    {
        SingleReader = false,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public ValueTask RegisterPeerAsync(PeerId localPeerId, string endpointAddress, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(endpointAddress);
        _peerEndpoints[localPeerId.Value] = endpointAddress;
        State = ConnectionState.Connected;
        return ValueTask.CompletedTask;
    }

    public ValueTask<string?> ResolvePeerEndpointAsync(PeerId targetPeerId, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();
        var found = _peerEndpoints.TryGetValue(targetPeerId.Value, out var endpoint) ? endpoint : null;
        return ValueTask.FromResult(found);
    }

    public ValueTask SendSignalAsync(SignalingMessage message, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(message);
        State = ConnectionState.Signaling;
        return _signals.Writer.WriteAsync(message, cancellationToken);
    }

    public ValueTask<SignalingMessage> ReceiveSignalAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        return _signals.Reader.ReadAsync(cancellationToken);
    }

    protected override ValueTask DisposeManagedAsync()
    {
        State = ConnectionState.Disconnected;
        _signals.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}
