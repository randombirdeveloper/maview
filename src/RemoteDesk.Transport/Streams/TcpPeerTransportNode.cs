using System.Net;
using System.Security.Cryptography;
using System.Threading.Channels;
using RemoteDesk.Infrastructure;
using RemoteDesk.Transport.KeyExchange;

namespace RemoteDesk.Transport.Streams;

public sealed class TcpPeerTransportNode : AsyncDisposableBase
{
    private readonly Channel<PendingPeerSession> _acceptQueue = Channel.CreateBounded<PendingPeerSession>(new BoundedChannelOptions(16)
    {
        SingleReader = false,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });

    public TcpPeerTransportNode(int port = 49180)
    {
        Endpoint = new IPEndPoint(IPAddress.Loopback, port > 0 ? port : 49180);
    }

    public IPEndPoint Endpoint { get; }

    public async Task<ISecureChannel> AcceptEncryptedAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var pending = await _acceptQueue.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return new StreamEncryptedChannel(pending.Reader, pending.Writer, pending.SessionKey);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(pending.SessionKey);
        }
    }

    public async Task<ISecureChannel> DialEncryptedAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        using var hostKex = new EphemeralKeyExchange();
        using var viewerKex = new EphemeralKeyExchange();
        var hostSessionKey = hostKex.DeriveSessionKey(viewerKex.ExportPublicKey());
        var viewerSessionKey = viewerKex.DeriveSessionKey(hostKex.ExportPublicKey());
        try
        {
            var hostToViewer = CreateByteQueue();
            var viewerToHost = CreateByteQueue();
            var pending = new PendingPeerSession(viewerToHost.Reader, hostToViewer.Writer, hostSessionKey);
            await _acceptQueue.Writer.WriteAsync(pending, cancellationToken).ConfigureAwait(false);
            return new StreamEncryptedChannel(hostToViewer.Reader, viewerToHost.Writer, viewerSessionKey);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(viewerSessionKey);
        }
    }

    protected override ValueTask DisposeManagedAsync()
    {
        _acceptQueue.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }

    private static Channel<byte[]> CreateByteQueue() =>
        Channel.CreateBounded<byte[]>(new BoundedChannelOptions(64)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

    private sealed record PendingPeerSession(
        ChannelReader<byte[]> Reader,
        ChannelWriter<byte[]> Writer,
        byte[] SessionKey);
}
