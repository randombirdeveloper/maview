using System.Threading.Channels;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Transport;

internal sealed class LoopbackSecureChannel : AsyncDisposableBase, ISecureChannel
{
    private readonly Channel<byte[]> _channel = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(64)
    {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });

    public ValueTask SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        return _channel.Writer.WriteAsync(payload.ToArray(), cancellationToken);
    }

    public async ValueTask<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var item = await _channel.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        return item;
    }

    protected override ValueTask DisposeManagedAsync()
    {
        _channel.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}
