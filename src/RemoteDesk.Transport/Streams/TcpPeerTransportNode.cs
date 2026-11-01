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
            return new StreamEncryptedChannel(pending.Reader, pending.Writer, pending.Security);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(pending.Security.SendKey);
            CryptographicOperations.ZeroMemory(pending.Security.ReceiveKey);
        }
    }

    public async Task<ISecureChannel> DialEncryptedAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        using var hostKex = new EphemeralKeyExchange();
        using var viewerKex = new EphemeralKeyExchange();
        var (hostSendKey, hostRecvKey) = hostKex.DeriveSessionKeys(viewerKex.ExportPublicKey());
        var (viewerRecvKey, viewerSendKey) = viewerKex.DeriveSessionKeys(hostKex.ExportPublicKey());
        try
        {
            var hostToViewer = CreateByteQueue();
            var viewerToHost = CreateByteQueue();
            var hostSecurity = new ChannelSecurityContext
            {
                SendKey = hostSendKey,
                ReceiveKey = hostRecvKey,
                SendDirection = 1,
                ExpectedReceiveDirection = 2
            };
            var viewerSecurity = new ChannelSecurityContext
            {
                SendKey = viewerSendKey,
                ReceiveKey = viewerRecvKey,
                SendDirection = 2,
                ExpectedReceiveDirection = 1
            };
            var pending = new PendingPeerSession(viewerToHost.Reader, hostToViewer.Writer, hostSecurity);
            await _acceptQueue.Writer.WriteAsync(pending, cancellationToken).ConfigureAwait(false);
            return new StreamEncryptedChannel(hostToViewer.Reader, viewerToHost.Writer, viewerSecurity);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(viewerSendKey);
            CryptographicOperations.ZeroMemory(viewerRecvKey);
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
        ChannelSecurityContext Security);
}
