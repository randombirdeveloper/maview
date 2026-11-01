using System.Buffers;
using System.Runtime.InteropServices;
using RemoteDesk.Domain;

namespace RemoteDesk.Capture;

public sealed class SimulatedDesktopFrameSource(FramePool framePool) : IFrameSource
{
    public const int DefaultWidth = 320;
    public const int DefaultHeight = 180;
    public const int LiveWidth = 1280;
    public const int LiveHeight = 720;
    public const int BytesPerPixel = 4;
    private const int ScaleFactor = 4;
    private int _frameCounter;

    public void AttachExcludedWindow(IntPtr windowHandle) => _ = windowHandle;

    public Task<FrameLease> CaptureFrameAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lease = framePool.Rent(DefaultWidth * DefaultHeight * BytesPerPixel);
        RenderScene(lease.Memory.Span, sessionId);
        return Task.FromResult(lease);
    }

    public Task<FrameLease> CaptureLiveFrameAsync(SessionId sessionId, CancellationToken cancellationToken) =>
        CaptureLiveFrameAsync(sessionId, FrameGeometry.DefaultLive, cancellationToken);

    public Task<FrameLease> CaptureLiveFrameAsync(
        SessionId sessionId,
        FrameGeometry geometry,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lease = framePool.Rent(geometry.ByteCount);
        if (geometry.Width == LiveWidth && geometry.Height == LiveHeight)
        {
            RenderLiveScene(lease.Memory.Span, sessionId);
        }
        else
        {
            RenderScene(lease.Memory.Span[..Math.Min(lease.Memory.Span.Length, DefaultWidth * DefaultHeight * BytesPerPixel)], sessionId);
        }

        return Task.FromResult(lease);
    }

    public void RenderScene(Span<byte> buffer, SessionId sessionId)
    {
        var tick = Interlocked.Increment(ref _frameCounter);
        RenderDesktopScene(buffer, sessionId, tick);
    }

    public void RenderLiveScene(Span<byte> buffer, SessionId sessionId)
    {
        var smallLen = DefaultWidth * DefaultHeight * BytesPerPixel;
        var rented = ArrayPool<byte>.Shared.Rent(smallLen);
        try
        {
            var smallSpan = rented.AsSpan(0, smallLen);
            RenderScene(smallSpan, sessionId);
            UpscaleSceneToLive(smallSpan, buffer);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

    private static void UpscaleSceneToLive(ReadOnlySpan<byte> srcBytes, Span<byte> dstBytes)
    {
        var srcPixels = MemoryMarshal.Cast<byte, uint>(srcBytes);
        var dstPixels = MemoryMarshal.Cast<byte, uint>(dstBytes);
        for (var y = 0; y < DefaultHeight; y++)
        {
            UpscaleRowQuad(srcPixels.Slice(y * DefaultWidth, DefaultWidth), dstPixels, y * ScaleFactor);
        }
    }

    private static void UpscaleRowQuad(ReadOnlySpan<uint> srcRow, Span<uint> dstPixels, int dstStartY)
    {
        var firstRow = dstPixels.Slice(dstStartY * LiveWidth, LiveWidth);
        for (var x = 0; x < DefaultWidth; x++)
        {
            firstRow.Slice(x * ScaleFactor, ScaleFactor).Fill(srcRow[x]);
        }

        firstRow.CopyTo(dstPixels.Slice((dstStartY + 1) * LiveWidth, LiveWidth));
        firstRow.CopyTo(dstPixels.Slice((dstStartY + 2) * LiveWidth, LiveWidth));
        firstRow.CopyTo(dstPixels.Slice((dstStartY + 3) * LiveWidth, LiveWidth));
    }

    private static void RenderDesktopScene(Span<byte> buffer, SessionId sessionId, int tick)
    {
        var seed = Math.Abs(sessionId.GetHashCode());
        var accentR = (byte)(90 + (seed % 140));
        var accentG = (byte)(70 + ((seed / 7) % 140));
        var accentB = (byte)(120 + ((seed / 13) % 120));
        for (var y = 0; y < DefaultHeight; y++)
        {
            RenderScanline(buffer, y, tick, (accentR, accentG, accentB));
        }
    }

    private static void RenderScanline(
        Span<byte> buffer,
        int y,
        int tick,
        (byte R, byte G, byte B) accent)
    {
        var rowOffset = y * DefaultWidth * BytesPerPixel;
        for (var x = 0; x < DefaultWidth; x++)
        {
            var pixelOffset = rowOffset + (x * BytesPerPixel);
            WritePixel(buffer.Slice(pixelOffset, BytesPerPixel), (x, y, tick), accent);
        }
    }

    private static void WritePixel(
        Span<byte> pixel,
        (int X, int Y, int Tick) pos,
        (byte R, byte G, byte B) accent)
    {
        if (pos.Y >= DefaultHeight - 18)
        {
            RenderTaskbarPixel(pixel, pos.X, accent);
            return;
        }

        if (IsInsideWindowCard(pos.X, pos.Y))
        {
            RenderWindowPixel(pixel, pos, accent);
            return;
        }

        var grad = (byte)(34 + ((pos.Y * 38) / DefaultHeight));
        SetBgra(pixel, (byte)(grad + (accent.B / 5)), (byte)(grad + (accent.G / 6)), (byte)(grad + (accent.R / 5)));
    }

    private static void RenderTaskbarPixel(Span<byte> pixel, int x, (byte R, byte G, byte B) accent)
    {
        if (x is >= 8 and <= 32)
        {
            SetBgra(pixel, accent.B, accent.G, accent.R);
            return;
        }

        SetBgra(pixel, 24, 26, 32);
    }

    private static bool IsInsideWindowCard(int x, int y) =>
        x is >= 22 and <= 298 && y is >= 16 and <= 150;

    private static void RenderWindowPixel(
        Span<byte> pixel,
        (int X, int Y, int Tick) pos,
        (byte R, byte G, byte B) accent)
    {
        if (pos.Y <= 34)
        {
            SetBgra(pixel, accent.B, accent.G, accent.R);
            return;
        }

        if (pos.X <= 74)
        {
            SetBgra(pixel, 38, 41, 48);
            return;
        }

        var waveX = (pos.X + (pos.Tick * 5)) % 56;
        var isPulseBar = (pos.Y is >= 54 and <= 72 && waveX < 32) ||
                         (pos.Y is >= 88 and <= 104 && ((pos.X + (pos.Tick * 3)) % 48) < 24) ||
                         (pos.Y is >= 118 and <= 132 && pos.X is >= 90 and <= 270);
        if (isPulseBar)
        {
            SetBgra(pixel, accent.B, accent.G, accent.R);
            return;
        }

        SetBgra(pixel, 54, 58, 68);
    }

    private static void SetBgra(Span<byte> pixel, byte b, byte g, byte r)
    {
        pixel[0] = b;
        pixel[1] = g;
        pixel[2] = r;
        pixel[3] = 255;
    }
}
