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
        (int)kind <= 9 ? ResolvePrimarySvgPath(kind) : ResolveSecondarySvgPath(kind);

    private static string ResolvePrimarySvgPath(LucideIconKind kind) =>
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
            _ => throw new UnreachableException()
        };

    private static string ResolveSecondarySvgPath(LucideIconKind kind) =>
        kind switch
        {
            LucideIconKind.UserCheck => "M12 11 A4 4 0 1 0 8 7 A4 4 0 0 0 12 11 Z M4 21 V19 A4 4 0 0 1 8 15 H13 M16 18 L18 20 L22 16",
            LucideIconKind.Globe => "M12 2 A10 10 0 1 0 22 12 A10 10 0 0 0 12 2 Z M2 12 H22 M12 2 C15 5 15 19 12 22 C9 19 9 5 12 2 Z",
            LucideIconKind.Copy => "M9 9 H20 V20 H9 Z M5 15 H4 A1 1 0 0 1 3 14 V4 A1 1 0 0 1 4 3 H14 A1 1 0 0 1 15 4 V5",
            LucideIconKind.Eye => "M2 12 C5 6 19 6 22 12 C19 18 5 18 2 12 Z M12 9 A3 3 0 1 0 15 12 A3 3 0 0 0 12 9 Z",
            LucideIconKind.EyeOff => "M3 3 L21 21 M10.6 10.6 A2 2 0 0 0 13.4 13.4 M2 12 C4.5 7.5 14 5.5 19.5 9.5 M22 12 C19.5 16.5 10 18.5 4.5 14.5",
            LucideIconKind.Trash => "M3 6 H21 M8 6 V4 A1 1 0 0 1 9 3 H15 A1 1 0 0 1 16 4 V6 M6 6 V20 A1 1 0 0 0 7 21 H17 A1 1 0 0 0 18 20 V6",
            LucideIconKind.Activity => "M22 12 H18 L15 21 L9 3 L6 12 H2",
            LucideIconKind.ChevronDown => "M6 9 L12 15 L18 9",
            LucideIconKind.Palette => "M12 2 A10 10 0 0 0 2 12 A10 10 0 0 0 12 22 A2.5 2.5 0 0 0 14.5 19.5 C14.5 18.8 14.2 18.2 13.8 17.8 C13.4 17.4 13.8 16.5 14.5 16.5 H16 A6 6 0 0 0 22 10.5 C22 5.8 17.5 2 12 2 Z M7.5 10.5 A1.5 1.5 0 1 0 9 12 M12 7.5 A1.5 1.5 0 1 0 13.5 9 M16.5 10.5 A1.5 1.5 0 1 0 18 12",
            _ => throw new UnreachableException()
        };
}
