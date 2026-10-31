using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Media;

namespace RemoteDesk.Desktop.Icons;

internal static class VectorIconFactory
{
    public static PathIcon Create(LucideIconKind kind, double size, IBrush foreground) =>
        new()
        {
            Width = size,
            Height = size,
            Foreground = foreground,
            Data = StreamGeometry.Parse(ResolveSvgPath(kind))
        };

    private static string ResolveSvgPath(LucideIconKind kind) =>
        kind switch
        {
            LucideIconKind.Monitor => "M4 3 H20 A2 2 0 0 1 22 5 V15 A2 2 0 0 1 20 17 H4 A2 2 0 0 1 2 15 V5 A2 2 0 0 1 4 3 Z M8 21 H16 M12 17 V21",
            LucideIconKind.History => "M12 2 A10 10 0 1 0 22 12 A10 10 0 0 0 12 2 Z M12 6 V12 L16 14",
            LucideIconKind.Shield => "M12 2 L20 5 V11 C20 16.5 16.5 20.7 12 22 C7.5 20.7 4 16.5 4 11 V5 L12 2 Z",
            LucideIconKind.Settings => "M12 8 A4 4 0 1 0 16 12 A4 4 0 0 0 12 8 Z M12 2 V5 M12 19 V22 M2 12 H5 M19 12 H22 M4.9 4.9 L7 7 M17 17 L19.1 19.1 M19.1 4.9 L17 7 M7 17 L4.9 19.1",
            LucideIconKind.Link => "M10 13 A5 5 0 0 0 17.5 13.5 L20.5 10.5 A5 5 0 0 0 13.5 3.5 L11.8 5.2 M14 11 A5 5 0 0 0 6.5 10.5 L3.5 13.5 A5 5 0 0 0 10.5 20.5 L12.2 18.8",
            LucideIconKind.Key => "M7.5 10 A4.5 4.5 0 1 0 12 14.5 L21 5.5 L19 3.5 M16 6.5 L18.5 9",
            LucideIconKind.Refresh => "M21 4 V10 H15 M3 20 V14 H9 M4.9 9 A9 9 0 0 1 19.5 7.5 L21 10 M19.1 15 A9 9 0 0 1 4.5 16.5 L3 14",
            LucideIconKind.Check => "M4 12.5 L9.5 18 L20 6",
            LucideIconKind.Close => "M6 6 L18 18 M18 6 L6 18",
            LucideIconKind.Lock => "M6 11 H18 A2 2 0 0 1 20 13 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V13 A2 2 0 0 1 6 11 Z M8 11 V7 A4 4 0 0 1 16 7 V11",
            LucideIconKind.UserCheck => "M12 11 A4 4 0 1 0 8 7 A4 4 0 0 0 12 11 Z M4 21 V19 A4 4 0 0 1 8 15 H13 M16 18 L18 20 L22 16",
            LucideIconKind.Globe => "M12 2 A10 10 0 1 0 22 12 A10 10 0 0 0 12 2 Z M2 12 H22 M12 2 C15 5 15 19 12 22 C9 19 9 5 12 2 Z",
            _ => throw new UnreachableException()
        };
}
