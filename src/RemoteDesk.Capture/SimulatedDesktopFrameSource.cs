using RemoteDesk.Domain;

namespace RemoteDesk.Capture;

public sealed class SimulatedDesktopFrameSource(FramePool framePool) : IFrameSource
{
    public const int DefaultWidth = 320;
    public const int DefaultHeight = 180;
    public const int BytesPerPixel = 4;
    private int _frameCounter;

    public Task<FrameLease> CaptureFrameAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tick = Interlocked.Increment(ref _frameCounter);
        var lease = framePool.Rent(DefaultWidth * DefaultHeight * BytesPerPixel);
        RenderDesktopScene(lease.Memory.Span, sessionId, tick);
        return Task.FromResult(lease);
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
            SetBgra(pixel, 28, 30, 36);
            return;
        }

        if (IsInsideWindowCard(pos.X, pos.Y))
        {
            RenderWindowPixel(pixel, pos, accent);
            return;
        }

        var grad = (byte)(18 + ((pos.Y * 24) / DefaultHeight));
        SetBgra(pixel, (byte)(grad + (accent.B / 8)), (byte)(grad + (accent.G / 10)), (byte)(grad + (accent.R / 8)));
    }

    private static bool IsInsideWindowCard(int x, int y) =>
        x is >= 28 and <= 292 && y is >= 20 and <= 144;

    private static void RenderWindowPixel(
        Span<byte> pixel,
        (int X, int Y, int Tick) pos,
        (byte R, byte G, byte B) accent)
    {
        if (pos.Y <= 36)
        {
            SetBgra(pixel, accent.B, accent.G, accent.R);
            return;
        }

        var waveX = (pos.X + (pos.Tick * 4)) % 64;
        var isPulseBar = pos.Y is >= 78 and <= 96 && waveX < 28;
        if (isPulseBar)
        {
            SetBgra(pixel, accent.B, accent.G, accent.R);
            return;
        }

        SetBgra(pixel, 46, 49, 56);
    }

    private static void SetBgra(Span<byte> pixel, byte b, byte g, byte r)
    {
        pixel[0] = b;
        pixel[1] = g;
        pixel[2] = r;
        pixel[3] = 255;
    }
}
