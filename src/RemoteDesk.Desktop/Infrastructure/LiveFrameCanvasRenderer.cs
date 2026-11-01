using System.Runtime.InteropServices;
using Avalonia.Media.Imaging;
using RemoteDesk.Capture;
using RemoteDesk.Input;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class LiveFrameCanvasRenderer
{
    public const int Width = DesktopScreenFrameSource.LiveWidth;
    public const int Height = DesktopScreenFrameSource.LiveHeight;
    private const int BytesPerPixel = SimulatedDesktopFrameSource.BytesPerPixel;
    private byte[] _latestFrame = new byte[Width * Height * BytesPerPixel];
    private byte[] _compositedFrame = new byte[Width * Height * BytesPerPixel];
    private WriteableBitmap _bitmap = FrameBitmapRenderer.CreateBitmap(Width, Height);
    private (int MinY, int MaxY) _dirtyRows = (0, -1);
    private bool _hasFrame;

    public int CurrentWidth { get; private set; } = Width;

    public int CurrentHeight { get; private set; } = Height;

    public WriteableBitmap Bitmap => _bitmap;

    public void UpdateFrame(
        ReadOnlySpan<byte> bgraFrame,
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState) =>
        UpdateFrame(bgraFrame, new FrameGeometry(CurrentWidth, CurrentHeight), cursor, pointerState, RemoteCursorState.DefaultArrow(cursor.X, cursor.Y));

    public void UpdateFrame(
        ReadOnlySpan<byte> bgraFrame,
        FrameGeometry geometry,
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState,
        RemoteCursorState remoteCursor)
    {
        EnsureGeometry(geometry.Width, geometry.Height);
        var frameBytes = CurrentWidth * CurrentHeight * BytesPerPixel;
        if (bgraFrame.Length < frameBytes)
        {
            return;
        }

        bgraFrame[..frameBytes].CopyTo(_latestFrame);
        Buffer.BlockCopy(_latestFrame, 0, _compositedFrame, 0, frameBytes);
        _dirtyRows = (0, -1);
        _hasFrame = true;
        RenderOverlayToBitmap(cursor, pointerState, remoteCursor);
    }

    public void RedrawOverlay(
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState) =>
        RedrawOverlay(cursor, pointerState, RemoteCursorState.DefaultArrow(cursor.X, cursor.Y));

    public void RedrawOverlay(
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState,
        RemoteCursorState remoteCursor)
    {
        if (!_hasFrame)
        {
            return;
        }

        RestoreDirtyRows();
        RenderOverlayToBitmap(cursor, pointerState, remoteCursor);
    }

    private void EnsureGeometry(int width, int height)
    {
        if (width <= 0 || height <= 0 || (width == CurrentWidth && height == CurrentHeight))
        {
            return;
        }

        CurrentWidth = width;
        CurrentHeight = height;
        var bytes = width * height * BytesPerPixel;
        _latestFrame = new byte[bytes];
        _compositedFrame = new byte[bytes];
        _bitmap = FrameBitmapRenderer.CreateBitmap(width, height);
    }

    private void RestoreDirtyRows()
    {
        if (_dirtyRows.MaxY < _dirtyRows.MinY)
        {
            return;
        }

        var stride = CurrentWidth * BytesPerPixel;
        var startByte = _dirtyRows.MinY * stride;
        var byteCount = ((_dirtyRows.MaxY - _dirtyRows.MinY) + 1) * stride;
        Buffer.BlockCopy(_latestFrame, startByte, _compositedFrame, startByte, Math.Min(byteCount, _compositedFrame.Length - startByte));
        _dirtyRows = (0, -1);
    }

    private void RenderOverlayToBitmap(
        (int X, int Y) cursor,
        (bool IsDragging, int StartX, int StartY, bool IsPressed) pointerState,
        RemoteCursorState remoteCursor)
    {
        var span = _compositedFrame.AsSpan();
        var (minY, maxY) = (CurrentHeight, -1);
        if (pointerState.IsDragging)
        {
            DrawDragSelectionBox(span, (pointerState.StartX, pointerState.StartY), cursor);
            minY = Math.Min(minY, Math.Clamp(Math.Min(pointerState.StartY, cursor.Y) - 2, 0, CurrentHeight - 1));
            maxY = Math.Max(maxY, Math.Clamp(Math.Max(pointerState.StartY, cursor.Y) + 2, 0, CurrentHeight - 1));
        }

        if (cursor.X >= 0 && cursor.Y >= 0 && remoteCursor.IsVisible)
        {
            DrawCursorShape(span, cursor, remoteCursor.ShapeKind, pointerState.IsPressed);
            minY = Math.Min(minY, Math.Clamp(cursor.Y - 14, 0, CurrentHeight - 1));
            maxY = Math.Max(maxY, Math.Clamp(cursor.Y + 18, 0, CurrentHeight - 1));
        }

        _dirtyRows = (minY, maxY);
        using var fb = _bitmap.Lock();
        Marshal.Copy(_compositedFrame, 0, fb.Address, CurrentWidth * CurrentHeight * BytesPerPixel);
    }

    private void DrawDragSelectionBox(Span<byte> buffer, (int X, int Y) start, (int X, int Y) end)
    {
        var minX = Math.Clamp(Math.Min(start.X, end.X), 0, CurrentWidth - 1);
        var maxX = Math.Clamp(Math.Max(start.X, end.X), 0, CurrentWidth - 1);
        var minY = Math.Clamp(Math.Min(start.Y, end.Y), 0, CurrentHeight - 1);
        var maxY = Math.Clamp(Math.Max(start.Y, end.Y), 0, CurrentHeight - 1);
        if (maxX - minX < 4 && maxY - minY < 4)
        {
            return;
        }

        TintSelectionInterior(buffer, (minX, minY), (maxX, maxY));
        DrawSelectionBorder(buffer, (minX, minY), (maxX, maxY));
    }

    private void TintSelectionInterior(Span<byte> buffer, (int MinX, int MinY) min, (int MaxX, int MaxY) max)
    {
        var stride = CurrentWidth * BytesPerPixel;
        for (var y = min.MinY + 2; y <= max.MaxY - 2; y += 2)
        {
            var rowOffset = y * stride;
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

    private void DrawSelectionBorder(Span<byte> buffer, (int MinX, int MinY) min, (int MaxX, int MaxY) max)
    {
        for (var x = min.MinX; x <= max.MaxX; x++)
        {
            SetPixel(buffer, x, min.MinY, isOutline: false);
            SetPixel(buffer, x, max.MaxY, isOutline: false);
        }

        for (var y = min.MinY; y <= max.MaxY; y++)
        {
            SetPixel(buffer, min.MinX, y, isOutline: false);
            SetPixel(buffer, max.MaxX, y, isOutline: false);
        }
    }

    private void DrawCursorShape(Span<byte> buffer, (int X, int Y) cursor, CursorShapeKind shape, bool isPressed)
    {
        if (isPressed)
        {
            DrawClickPulseRing(buffer, cursor.X, cursor.Y);
        }

        switch (shape)
        {
            case CursorShapeKind.IBeam:
                DrawIBeamCursor(buffer, cursor.X, cursor.Y);
                break;
            case CursorShapeKind.Crosshair:
                DrawCrosshairCursor(buffer, cursor.X, cursor.Y);
                break;
            default:
                DrawArrowCursor(buffer, cursor.X, cursor.Y);
                break;
        }
    }

    private void DrawClickPulseRing(Span<byte> buffer, int cx, int cy)
    {
        for (var dy = -12; dy <= 12; dy++)
        {
            for (var dx = -12; dx <= 12; dx++)
            {
                var distSq = (dx * dx) + (dy * dy);
                if (distSq is >= 72 and <= 144)
                {
                    SetPixel(buffer, cx + dx, cy + dy, isOutline: false);
                }
            }
        }
    }

    private void DrawArrowCursor(Span<byte> buffer, int cx, int cy)
    {
        for (var dy = 0; dy < 16; dy++)
        {
            var rowWidth = dy < 11 ? dy + 1 : Math.Max(2, 16 - dy);
            for (var dx = 0; dx <= rowWidth; dx++)
            {
                var isEdge = dx == 0 || dx == rowWidth || dy == 15;
                SetPixel(buffer, cx + dx, cy + dy, isEdge);
            }
        }
    }

    private void DrawIBeamCursor(Span<byte> buffer, int cx, int cy)
    {
        for (var y = cy - 8; y <= cy + 8; y++)
        {
            SetPixel(buffer, cx, y, isOutline: false);
        }

        for (var x = cx - 3; x <= cx + 3; x++)
        {
            SetPixel(buffer, x, cy - 8, isOutline: false);
            SetPixel(buffer, x, cy + 8, isOutline: false);
        }
    }

    private void DrawCrosshairCursor(Span<byte> buffer, int cx, int cy)
    {
        for (var i = -8; i <= 8; i++)
        {
            if (Math.Abs(i) > 2)
            {
                SetPixel(buffer, cx + i, cy, isOutline: false);
                SetPixel(buffer, cx, cy + i, isOutline: false);
            }
        }
    }

    private void SetPixel(Span<byte> buffer, int x, int y, bool isOutline)
    {
        if ((uint)x >= CurrentWidth || (uint)y >= CurrentHeight)
        {
            return;
        }

        var offset = (y * CurrentWidth * BytesPerPixel) + (x * BytesPerPixel);
        buffer[offset] = isOutline ? (byte)20 : (byte)110;
        buffer[offset + 1] = isOutline ? (byte)24 : (byte)255;
        buffer[offset + 2] = isOutline ? (byte)30 : (byte)80;
        buffer[offset + 3] = 255;
    }
}
