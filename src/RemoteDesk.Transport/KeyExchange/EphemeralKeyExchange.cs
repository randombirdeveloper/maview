using System.Security.Cryptography;
using System.Text;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Transport.KeyExchange;

internal sealed class EphemeralKeyExchange : DisposableBase
{
    private static readonly byte[] KeyDerivationInfo = Encoding.ASCII.GetBytes("Maview-SessionKey-v1");
    private readonly byte[] _pkcs8PrivateKey;
    private readonly byte[] _subjectPublicKey;

    public EphemeralKeyExchange()
    {
        using var ecdh = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        _pkcs8PrivateKey = ecdh.ExportPkcs8PrivateKey();
        _subjectPublicKey = ecdh.PublicKey.ExportSubjectPublicKeyInfo();
    }

    public byte[] ExportPublicKey()
    {
        ThrowIfDisposed();
        return _subjectPublicKey.ToArray();
    }

    public byte[] DeriveSessionKey(ReadOnlySpan<byte> remotePublicKeyBytes)
    {
        ThrowIfDisposed();
        using var local = ECDiffieHellman.Create();
        local.ImportPkcs8PrivateKey(_pkcs8PrivateKey, out _);
        using var remote = ECDiffieHellman.Create();
        remote.ImportSubjectPublicKeyInfo(remotePublicKeyBytes, out _);
        var rawSecret = local.DeriveRawSecretAgreement(remote.PublicKey);
        try
        {
            return HKDF.DeriveKey(HashAlgorithmName.SHA256, rawSecret, 32, null, KeyDerivationInfo);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(rawSecret);
        }
    }

    protected override void DisposeManaged() =>
        CryptographicOperations.ZeroMemory(_pkcs8PrivateKey);
}
