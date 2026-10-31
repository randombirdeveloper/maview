using System.Buffers.Binary;
using System.Security.Cryptography;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Transport.KeyExchange;

internal sealed class AesGcmPacketCipher : DisposableBase
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly byte[] _sessionKey;
    private long _nonceCounter;

    public AesGcmPacketCipher(ReadOnlySpan<byte> sessionKey)
    {
        if (sessionKey.Length != 32)
        {
            throw new ArgumentException("Session key must be 32 bytes.", nameof(sessionKey));
        }

        _sessionKey = sessionKey.ToArray();
    }

    public byte[] Encrypt(ReadOnlySpan<byte> plaintext)
    {
        ThrowIfDisposed();
        var output = new byte[NonceSize + TagSize + plaintext.Length];
        var nonce = output.AsSpan(0, NonceSize);
        var tag = output.AsSpan(NonceSize, TagSize);
        var ciphertext = output.AsSpan(NonceSize + TagSize);
        BinaryPrimitives.WriteInt64BigEndian(nonce[4..], Interlocked.Increment(ref _nonceCounter));
        using var aesGcm = new AesGcm(_sessionKey, TagSize);
        aesGcm.Encrypt(nonce, plaintext, ciphertext, tag);
        return output;
    }

    public byte[] Decrypt(ReadOnlySpan<byte> frame)
    {
        ThrowIfDisposed();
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

    protected override void DisposeManaged() =>
        CryptographicOperations.ZeroMemory(_sessionKey);
}
