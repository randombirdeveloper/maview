using System.Security.Cryptography;
using RemoteDesk.Domain;
using RemoteDesk.Sessions.Abstractions;

namespace RemoteDesk.Sessions.Thumbnails;

internal sealed class ThumbnailStore(ThumbnailPathResolver pathResolver) : IThumbnailStore
{
    private static readonly ReadOnlyMemory<byte> PlaceholderBytes = "PLACEHOLDER"u8.ToArray();

    public async Task<ThumbnailRef> SaveAsync(
        SessionId sessionId,
        ReadOnlyMemory<byte> rawFrameBytes,
        CancellationToken cancellationToken)
    {
        var sessionDir = pathResolver.ResolveSessionDirectory(sessionId);
        Directory.CreateDirectory(sessionDir);

        var encoded = ThumbnailEncoder.EncodeToWebp(rawFrameBytes.Span);
        var hash = ComputeSha256(encoded);
        var tempPath = pathResolver.ResolveTempFilePath(sessionId);
        var finalPath = pathResolver.ResolveImagePath(sessionId);

        await File.WriteAllBytesAsync(tempPath, encoded, cancellationToken).ConfigureAwait(false);
        File.Move(tempPath, finalPath.Value, overwrite: true);
        await File.WriteAllTextAsync(
            pathResolver.ResolveHashFilePath(sessionId),
            hash.Value,
            cancellationToken).ConfigureAwait(false);

        return new ThumbnailRef(sessionId, finalPath, hash);
    }

    public async Task<ThumbnailReadResult> ReadVerifiedAsync(
        SessionId sessionId,
        CancellationToken cancellationToken)
    {
        var imagePath = pathResolver.ResolveImagePath(sessionId).Value;
        var hashPath = pathResolver.ResolveHashFilePath(sessionId);
        if (!File.Exists(imagePath) || !File.Exists(hashPath))
        {
            return CreatePlaceholder(sessionId);
        }

        var bytes = await File.ReadAllBytesAsync(imagePath, cancellationToken).ConfigureAwait(false);
        var expectedHashText = await File.ReadAllTextAsync(hashPath, cancellationToken).ConfigureAwait(false);
        var actualHash = ComputeSha256(bytes);

        return string.Equals(actualHash.Value, expectedHashText.Trim(), StringComparison.OrdinalIgnoreCase)
            ? new ThumbnailReadResult(sessionId, bytes, IsPlaceholder: false)
            : CreatePlaceholder(sessionId);
    }

    public void Delete(SessionId sessionId)
    {
        var dir = pathResolver.ResolveSessionDirectory(sessionId);
        if (Directory.Exists(dir))
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static ThumbnailReadResult CreatePlaceholder(SessionId sessionId) =>
        new(sessionId, PlaceholderBytes, IsPlaceholder: true);

    private static ThumbnailHash ComputeSha256(ReadOnlySpan<byte> bytes)
    {
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(bytes, digest);
        return new ThumbnailHash(Convert.ToHexString(digest));
    }
}
