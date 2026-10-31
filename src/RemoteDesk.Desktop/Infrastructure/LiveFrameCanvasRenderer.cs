using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RemoteDesk.Capture;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class LiveFrameCanvasRenderer
{
    public const int Width = DesktopScreenFrameSource.LiveWidth;
    public const int Height = DesktopScreenFrameSource.LiveHeight;
    private const int BytesPerPixel = SimulatedDesktopFrameSource.BytesPerPixel;
    private const int RowStride = Width * BytesPerPixel;
    private const int FrameByteCount = Width * Height * BytesPerPixel;
    private readonly byte[] _latestFrame = new byte[FrameByteCount];
    private readonly byte[] _compositedFrame = new byte[FrameByteCount];
    private (int MinY, int MaxY) _dirtyRows = (0, -1);
    private bool _hasFrame;

    public WriteableBitmap Bitmap { get; } = new(
        new PixelSize(Width, Height),
        new Vector(96, 96),
        PixelFormat.Bgra8888,
        AlphaFormat.Opaque);

    public void UpdateFrame(
        ReadOnlySpan<byte> bgraFrame,
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState)
    {
        if (bgraFrame.Length < FrameByteCount)
        {
            return;
        }

        bgraFrame[..FrameByteCount].CopyTo(_latestFrame);
        Buffer.BlockCopy(_latestFrame, 0, _compositedFrame, 0, FrameByteCount);
        _dirtyRows = (0, -1);
        _hasFrame = true;
        RenderOverlayToBitmap(cursor, pointerState);
    }

    public void RedrawOverlay(
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState)
    {
        if (!_hasFrame)
        {
            return;
        }

        RestoreDirtyRows();
        RenderOverlayToBitmap(cursor, pointerState);
    }

    private void RestoreDirtyRows()
    {
        if (_dirtyRows.MaxY < _dirtyRows.MinY)
        {
            return;
        }

        var startByte = _dirtyRows.MinY * RowStride;
        var byteCount = ((_dirtyRows.MaxY - _dirtyRows.MinY) + 1) * RowStride;
        Buffer.BlockCopy(_latestFrame, startByte, _compositedFrame, startByte, byteCount);
        _dirtyRows = (0, -1);
    }

    private void RenderOverlayToBitmap(
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState)
    {
        var span = _compositedFrame.AsSpan();
        var minY = Height;
        var maxY = -1;
        if (pointerState.IsDragging)
        {
            DrawDragSelectionBox(span, (pointerState.StartX, pointerState.StartY), cursor);
            minY = Math.Min(minY, Math.Clamp(Math.Min(pointerState.StartY, cursor.Y) - 2, 0, Height - 1));
            maxY = Math.Max(maxY, Math.Clamp(Math.Max(pointerState.StartY, cursor.Y) + 2, 0, Height - 1));
        }

        if (cursor.X >= 0 && cursor.Y >= 0)
        {
            DrawRemoteCursor(span, cursor, pointerState.IsPressed);
            minY = Math.Min(minY, Math.Clamp(cursor.Y - 14, 0, Height - 1));
            maxY = Math.Max(maxY, Math.Clamp(cursor.Y + 18, 0, Height - 1));
        }

        _dirtyRows = (minY, maxY);
        using var fb = Bitmap.Lock();
        Marshal.Copy(_compositedFrame, 0, fb.Address, FrameByteCount);
    }

    private static void DrawDragSelectionBox(Span<byte> buffer, (int X, int Y) start, (int X, int Y) end)
    {
        var minX = Math.Clamp(Math.Min(start.X, end.X), 0, Width - 1);
        var maxX = Math.Clamp(Math.Max(start.X, end.X), 0, Width - 1);
        var minY = Math.Clamp(Math.Min(start.Y, end.Y), 0, Height - 1);
        var maxY = Math.Clamp(Math.Max(start.Y, end.Y), 0, Height - 1);
        if (maxX - minX < 4 && maxY - minY < 4)
        {
            return;
        }

        TintSelectionInterior(buffer, (minX, minY), (maxX, maxY));
        DrawSelectionBorder(buffer, (minX, minY), (maxX, maxY));
    }

    private static void TintSelectionInterior(Span<byte> buffer, (int MinX, int MinY) min, (int MaxX, int MaxY) max)
    {
        for (var y = min.MinY + 2; y <= max.MaxY - 2; y += 2)
        {
            var rowOffset = y * RowStride;
            for (var x = min.MinX + 2; x <= max.MaxX - 2; x += 2)
            {
                BlendHighlightPixel(buffer, rowOffset + (x * BytesPerPixel));
            }
        }
    }

    private static void BlendHighlightPixel(Span<byte> buffer, int offset)
    {
        buffer[offset] = (byte)((buffer[offset] + 240) >> 1);
        buffer[offset + 1] = (byte)((buffer[offset + 1] + 170) >> 1);
        buffer[offset + 2] = (byte)((buffer[offset + 2] + 60) >> 1);
        buffer[offset + 3] = 255;
    }

    private static void DrawSelectionBorder(Span<byte> buffer, (int MinX, int MinY) min, (int MaxX, int MaxY) max)
    {
        for (var x = min.MinX; x <= max.MaxX; x++)
        {
            SetCursorPixel(buffer, x, min.MinY, isOutline: false);
            SetCursorPixel(buffer, x, max.MaxY, isOutline: false);
        }

        for (var y = min.MinY; y <= max.MaxY; y++)
        {
            SetCursorPixel(buffer, min.MinX, y, isOutline: false);
            SetCursorPixel(buffer, max.MaxX, y, isOutline: false);
        }
    }

    private static void DrawRemoteCursor(Span<byte> buffer, (int X, int Y) cursor, bool isPressed)
    {
        if (isPressed)
        {
            DrawClickPulseRing(buffer, cursor.X, cursor.Y);
        }

        DrawArrowPointer(buffer, cursor.X, cursor.Y);
    }

    private static void DrawClickPulseRing(Span<byte> buffer, int cx, int cy)
    {
        for (var dy = -12; dy <= 12; dy++)
        {
            for (var dx = -12; dx <= 12; dx++)
            {
                var distSq = (dx * dx) + (dy * dy);
                if (distSq is >= 72 and <= 144)
                {
                    SetCursorPixel(buffer, cx + dx, cy + dy, isOutline: false);
                }
            }
        }
    }

    private static void DrawArrowPointer(Span<byte> buffer, int cx, int cy)
    {
        for (var dy = 0; dy < 16; dy++)
        {
            var rowWidth = dy < 11 ? dy + 1 : Math.Max(2, 16 - dy);
            for (var dx = 0; dx <= rowWidth; dx++)
            {
                var isEdge = dx == 0 || dx == rowWidth || dy == 15;
                SetCursorPixel(buffer, cx + dx, cy + dy, isEdge);
            }
        }
    }

    private static void SetCursorPixel(Span<byte> buffer, int x, int y, bool isOutline)
    {
        if ((uint)x >= Width || (uint)y >= Height)
        {
            return;
        }

        var offset = (y * RowStride) + (x * BytesPerPixel);
        buffer[offset] = isOutline ? (byte)20 : (byte)110;
        buffer[offset + 1] = isOutline ? (byte)24 : (byte)255;
        buffer[offset + 2] = isOutline ? (byte)30 : (byte)80;
        buffer[offset + 3] = 255;
    }
}
