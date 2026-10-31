using System.Buffers;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RemoteDesk.Capture;
using RemoteDesk.Sessions.Thumbnails;

namespace RemoteDesk.Desktop.Infrastructure;

internal static class FrameBitmapRenderer
{
    private const int Width = SimulatedDesktopFrameSource.DefaultWidth;
    private const int Height = SimulatedDesktopFrameSource.DefaultHeight;
    private const int FrameByteCount = Width * Height * SimulatedDesktopFrameSource.BytesPerPixel;
    private const int WebpHeaderLength = 8;

    public static WriteableBitmap CreateBlankBitmap() =>
        new(
            new PixelSize(Width, Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Opaque);

    public static void CopyFrameToBitmap(ReadOnlySpan<byte> bgraFrame, WriteableBitmap target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (bgraFrame.Length < FrameByteCount)
        {
            return;
        }

        var rented = ArrayPool<byte>.Shared.Rent(FrameByteCount);
        try
        {
            bgraFrame[..FrameByteCount].CopyTo(rented);
            using var fb = target.Lock();
            Marshal.Copy(rented, 0, fb.Address, FrameByteCount);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    public static WriteableBitmap CreateFromThumbnail(ThumbnailReadResult readResult)
    {
        ArgumentNullException.ThrowIfNull(readResult);
        var bitmap = CreateBlankBitmap();
        var span = readResult.Payload.Span;
        if (!readResult.IsPlaceholder && span.Length >= WebpHeaderLength + FrameByteCount)
        {
            CopyFrameToBitmap(span.Slice(WebpHeaderLength, FrameByteCount), bitmap);
            return bitmap;
        }

        RenderFallbackThumbnail(bitmap, readResult.SessionId.GetHashCode());
        return bitmap;
    }

    private static void RenderFallbackThumbnail(WriteableBitmap target, int seed)
    {
        var rented = ArrayPool<byte>.Shared.Rent(FrameByteCount);
        try
        {
            FillFallbackBuffer(rented.AsSpan(0, FrameByteCount), Math.Abs(seed));
            using var fb = target.Lock();
            Marshal.Copy(rented, 0, fb.Address, FrameByteCount);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static void FillFallbackBuffer(Span<byte> buffer, int seed)
    {
        var r = (byte)(80 + (seed % 120));
        var g = (byte)(70 + ((seed / 5) % 120));
        var b = (byte)(110 + ((seed / 11) % 120));
        for (var i = 0; i < FrameByteCount; i += 4)
        {
            buffer[i] = b;
            buffer[i + 1] = g;
            buffer[i + 2] = r;
            buffer[i + 3] = 255;
        }
    }
}
