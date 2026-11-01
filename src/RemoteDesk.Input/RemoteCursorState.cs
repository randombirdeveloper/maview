using System.Runtime.InteropServices;

namespace RemoteDesk.Input;

[StructLayout(LayoutKind.Auto)]
public readonly record struct RemoteCursorState(
    bool IsVisible,
    int ScreenX,
    int ScreenY,
    int HotspotX,
    int HotspotY,
    CursorShapeKind ShapeKind)
{
    public static RemoteCursorState Hidden => new(false, -1, -1, 0, 0, CursorShapeKind.Arrow);

    public static RemoteCursorState DefaultArrow(int x, int y) =>
        new(true, x, y, 0, 0, CursorShapeKind.Arrow);
}
