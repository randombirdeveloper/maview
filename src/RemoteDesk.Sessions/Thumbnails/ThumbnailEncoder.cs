namespace RemoteDesk.Sessions.Thumbnails;

internal sealed class ThumbnailEncoder
{
    private static readonly byte[] WebpMagicPrefix = "RIFFWEBP"u8.ToArray();

    public static byte[] EncodeToWebp(ReadOnlySpan<byte> rawFrameBytes)
    {
        var output = new byte[WebpMagicPrefix.Length + rawFrameBytes.Length];
        WebpMagicPrefix.CopyTo(output, 0);
        rawFrameBytes.CopyTo(output.AsSpan(WebpMagicPrefix.Length));
        return output;
    }
}
