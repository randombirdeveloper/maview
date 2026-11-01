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
    private readonly byte[] _sendKey;
    private readonly byte[] _receiveKey;
    private readonly byte _sendDirection;
    private readonly byte _expectedReceiveDirection;
    private long _sendSequence;
    private long _lastReceiveSequence;

    public StreamEncryptedChannel(
        ChannelReader<byte[]> reader,
        ChannelWriter<byte[]> writer,
        ChannelSecurityContext security)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(security);
        if (security.SendKey.Length != 32)
        {
            throw new ArgumentException("Send key must be 32 bytes.", nameof(security));
        }

        if (security.ReceiveKey.Length != 32)
        {
            throw new ArgumentException("Receive key must be 32 bytes.", nameof(security));
        }

        _reader = reader;
        _writer = writer;
        _sendKey = security.SendKey.ToArray();
        _receiveKey = security.ReceiveKey.ToArray();
        _sendDirection = security.SendDirection;
        _expectedReceiveDirection = security.ExpectedReceiveDirection;
    }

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
        _sendKey = sessionKey.ToArray();
        _receiveKey = sessionKey.ToArray();
        _sendDirection = 1;
        _expectedReceiveDirection = 1;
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
        CryptographicOperations.ZeroMemory(_sendKey);
        CryptographicOperations.ZeroMemory(_receiveKey);
        return ValueTask.CompletedTask;
    }

    private byte[] EncryptFrame(ReadOnlySpan<byte> plaintext)
    {
        var output = new byte[NonceSize + TagSize + plaintext.Length];
        var nonce = output.AsSpan(0, NonceSize);
        var tag = output.AsSpan(NonceSize, TagSize);
        var ciphertext = output.AsSpan(NonceSize + TagSize);
        nonce[0] = _sendDirection;
        BinaryPrimitives.WriteInt64BigEndian(nonce[4..], Interlocked.Increment(ref _sendSequence));
        using var cipher = new AesGcm(_sendKey, TagSize);
        cipher.Encrypt(nonce, plaintext, ciphertext, tag, nonce);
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
        if (_expectedReceiveDirection != 0 && nonce[0] != _expectedReceiveDirection)
        {
            throw new CryptographicException("Frame direction mismatch.");
        }

        var sequence = BinaryPrimitives.ReadInt64BigEndian(nonce[4..]);
        if (sequence <= _lastReceiveSequence)
        {
            throw new CryptographicException("Replayed or out-of-order frame.");
        }

        _lastReceiveSequence = sequence;
        var plaintext = new byte[ciphertext.Length];
        using var cipher = new AesGcm(_receiveKey, TagSize);
        cipher.Decrypt(nonce, ciphertext, tag, plaintext, nonce);
        return plaintext;
    }
}
