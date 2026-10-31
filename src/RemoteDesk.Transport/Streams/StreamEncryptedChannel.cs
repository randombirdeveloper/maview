using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Threading.Channels;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Transport.Streams;

internal sealed class StreamEncryptedChannel : AsyncDisposableBase, ISecureChannel
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly ChannelReader<byte[]> _reader;
    private readonly ChannelWriter<byte[]> _writer;
    private readonly byte[] _sessionKey;
    private long _nonceCounter;

    public StreamEncryptedChannel(
        ChannelReader<byte[]> reader,
        ChannelWriter<byte[]> writer,
        ReadOnlySpan<byte> sessionKey)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(writer);
        if (sessionKey.Length != 32)
        {
            throw new ArgumentException("Session key must be 32 bytes.", nameof(sessionKey));
        }

        _reader = reader;
        _writer = writer;
        _sessionKey = sessionKey.ToArray();
    }

    public ValueTask SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var encrypted = EncryptFrame(payload.Span);
        return _writer.WriteAsync(encrypted, cancellationToken);
    }

    public async ValueTask<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var encrypted = await _reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        return DecryptFrame(encrypted);
    }

    protected override ValueTask DisposeManagedAsync()
    {
        _writer.TryComplete();
        CryptographicOperations.ZeroMemory(_sessionKey);
        return ValueTask.CompletedTask;
    }

    private byte[] EncryptFrame(ReadOnlySpan<byte> plaintext)
    {
        var output = new byte[NonceSize + TagSize + plaintext.Length];
        var nonce = output.AsSpan(0, NonceSize);
        var tag = output.AsSpan(NonceSize, TagSize);
        var ciphertext = output.AsSpan(NonceSize + TagSize);
        BinaryPrimitives.WriteInt64BigEndian(nonce[4..], Interlocked.Increment(ref _nonceCounter));
        using var aesGcm = new AesGcm(_sessionKey, TagSize);
        aesGcm.Encrypt(nonce, plaintext, ciphertext, tag);
        return output;
    }

    private byte[] DecryptFrame(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("Encrypted frame is truncated.");
        }

        var nonce = frame[..NonceSize];
        var tag = frame.Slice(NonceSize, TagSize);
        var ciphertext = frame[(NonceSize + TagSize)..];
        var plaintext = new byte[ciphertext.Length];
        using var aesGcm = new AesGcm(_sessionKey, TagSize);
        aesGcm.Decrypt(nonce, ciphertext, tag, plaintext);
        return plaintext;
    }
}
