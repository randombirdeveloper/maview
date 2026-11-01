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

    public static string ResolveSvgPath(LucideIconKind kind) =>
        (int)kind <= 9 ? ResolvePrimarySvgPath(kind) : ResolveSecondarySvgPath(kind);

    private static string ResolvePrimarySvgPath(LucideIconKind kind) =>
        kind switch
        {
            LucideIconKind.Monitor => "F0 M3 3 H21 A1 1 0 0 1 22 4 V15 A1 1 0 0 1 21 16 H3 A1 1 0 0 1 2 15 V4 A1 1 0 0 1 3 3 Z M4.2 5.2 V13.8 H19.8 V5.2 Z M10.5 17 H13.5 V19.5 H17 V21.5 H7 V19.5 H10.5 Z",
            LucideIconKind.History => "F0 M12 2 A10 10 0 1 0 12 22 A10 10 0 1 0 12 2 Z M12 4.2 A7.8 7.8 0 1 0 12 19.8 A7.8 7.8 0 1 0 12 4.2 Z M11 6.5 H13 V11.4 L16.4 13.4 L15.4 15.1 L11 12.5 Z",
            LucideIconKind.Shield => "F0 M12 2 L20 5.5 V11.5 C20 16.8 16.5 20.8 12 22 C7.5 20.8 4 16.8 4 11.5 V5.5 Z M12 4.3 L18 6.9 V11.5 C18 15.6 15.4 18.8 12 19.9 C8.6 18.8 6 15.6 6 11.5 V6.9 Z M10.8 13.2 L8.4 10.8 L7 12.2 L10.8 16 L17 9.8 L15.6 8.4 Z",
            LucideIconKind.Settings => "F0 M10.4 1.6 L13.6 1.6 L14 4.7 L15.4 5.3 L18.2 3.5 L20.5 5.8 L18.7 8.6 L19.3 10 L22.4 10.4 L22.4 13.6 L19.3 14 L18.7 15.4 L20.5 18.2 L18.2 20.5 L15.4 18.7 L14 19.3 L13.6 22.4 L10.4 22.4 L10 19.3 L8.6 18.7 L5.8 20.5 L3.5 18.2 L5.3 15.4 L4.7 14 L1.6 13.6 L1.6 10.4 L4.7 10 L5.3 8.6 L3.5 5.8 L5.8 3.5 L8.6 5.3 L10 4.7 Z M12 8.2 A3.8 3.8 0 1 0 12 15.8 A3.8 3.8 0 1 0 12 8.2 Z",
            LucideIconKind.Link => "F0 M13.4 4.6 A5 5 0 0 1 20.5 11.7 L17.7 14.5 L16.3 13.1 L19.1 10.3 A3 3 0 0 0 14.8 6 L12 8.8 L10.6 7.4 Z M10.6 19.4 A5 5 0 0 1 3.5 12.3 L6.3 9.5 L7.7 10.9 L4.9 13.7 A3 3 0 0 0 9.2 18 L12 15.2 L13.4 16.6 Z M8.8 13.8 L13.8 8.8 L15.2 10.2 L10.2 15.2 Z",
            LucideIconKind.Key => "F0 M7.5 7 A5 5 0 1 0 12.1 14 H16 V17 H18.5 V14 H20.5 V16 H22.5 V11.5 H12.1 A5 5 0 0 0 7.5 7 Z M7.5 10 A2 2 0 1 0 7.5 14 A2 2 0 1 0 7.5 10 Z",
            LucideIconKind.Refresh => "F0 M12 3 A9 9 0 0 1 19.8 7.5 L21.5 5.8 V11.5 H15.8 L17.9 9.4 A6.5 6.5 0 0 0 6.1 9.2 L3.8 8.2 A9 9 0 0 1 12 3 Z M12 21 A9 9 0 0 1 4.2 16.5 L2.5 18.2 V12.5 H8.2 L6.1 14.6 A6.5 6.5 0 0 0 17.9 14.8 L20.2 15.8 A9 9 0 0 1 12 21 Z",
            LucideIconKind.Check => "F0 M9.5 18.2 L3.8 12.5 L5.6 10.7 L9.5 14.6 L18.4 5.7 L20.2 7.5 Z",
            LucideIconKind.Close => "F0 M6.4 4.6 L12 10.2 L17.6 4.6 L19.4 6.4 L13.8 12 L19.4 17.6 L17.6 19.4 L12 13.8 L6.4 19.4 L4.6 17.6 L10.2 12 L4.6 6.4 Z",
            LucideIconKind.Lock => "F0 M8 10 V7 A4 4 0 0 1 16 7 V10 H18 A2 2 0 0 1 20 12 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V12 A2 2 0 0 1 6 10 Z M10.2 10 V7 A1.8 1.8 0 0 1 13.8 7 V10 Z M10.8 14.2 H13.2 V18.5 H10.8 Z",
            _ => throw new UnreachableException()
        };

    private static string ResolveSecondarySvgPath(LucideIconKind kind) =>
        kind switch
        {
            LucideIconKind.UserCheck => "F0 M9 3.5 A4 4 0 1 0 9 11.5 A4 4 0 1 0 9 3.5 Z M9 5.7 A1.8 1.8 0 1 0 9 9.3 A1.8 1.8 0 1 0 9 5.7 Z M2 20.5 V18.5 A5 5 0 0 1 7 13.5 H11 A5 5 0 0 1 16 18.5 V20.5 H13.8 V18.5 A2.8 2.8 0 0 0 11 15.7 H7 A2.8 2.8 0 0 0 4.2 18.5 V20.5 Z M18.5 19.5 L16.3 17.3 L17.6 16 L18.5 16.9 L21.6 13.8 L22.9 15.1 Z",
            LucideIconKind.Globe => "F0 M12 2 A10 10 0 1 0 12 22 A10 10 0 1 0 12 2 Z M10.8 4.2 A7.8 7.8 0 0 0 4.2 10.8 H10.8 Z M13.2 4.2 V10.8 H19.8 A7.8 7.8 0 0 0 13.2 4.2 Z M4.2 13.2 A7.8 7.8 0 0 0 10.8 19.8 V13.2 Z M13.2 13.2 V19.8 A7.8 7.8 0 0 0 19.8 13.2 Z",
            LucideIconKind.Copy => "F0 M8 8 H20 A1 1 0 0 1 21 9 V20 A1 1 0 0 1 20 21 H8 A1 1 0 0 1 7 20 V9 A1 1 0 0 1 8 8 Z M9.2 10.2 V18.8 H18.8 V10.2 Z M4 3 H15 A1 1 0 0 1 16 4 V6.5 H13.8 V5.2 H5.2 V14.8 H6.2 V17 H4 A1 1 0 0 1 3 16 V4 A1 1 0 0 1 4 3 Z",
            LucideIconKind.Eye => "F0 M1.5 12 C4.5 6 9 4.5 12 4.5 C15 4.5 19.5 6 22.5 12 C19.5 18 15 19.5 12 19.5 C9 19.5 4.5 18 1.5 12 Z M4.2 12 C6.6 7.8 9.6 6.7 12 6.7 C14.4 6.7 17.4 7.8 19.8 12 C17.4 16.2 14.4 17.3 12 17.3 C9.6 17.3 6.6 16.2 4.2 12 Z M12 8.8 A3.2 3.2 0 1 0 12 15.2 A3.2 3.2 0 1 0 12 8.8 Z M12 10.6 A1.4 1.4 0 1 0 12 13.4 A1.4 1.4 0 1 0 12 10.6 Z",
            LucideIconKind.EyeOff => "F0 M12 4.5 C15.2 4.5 19.6 6.2 22.5 12 C21.3 14.4 19.8 16.2 18.1 17.4 L16.5 15.8 C17.8 14.9 19 13.6 19.8 12 C17.4 7.8 14.4 6.7 12 6.7 C10.9 6.7 9.8 6.9 8.7 7.4 L7 5.7 C8.6 4.9 10.3 4.5 12 4.5 Z M4.2 12 C6.6 16.2 9.6 17.3 12 17.3 C13.1 17.3 14.2 17.1 15.3 16.6 L17 18.3 C15.4 19.1 13.7 19.5 12 19.5 C8.8 19.5 4.4 17.8 1.5 12 C2.7 9.6 4.2 7.8 5.9 6.6 L7.5 8.2 C6.2 9.1 5 10.4 4.2 12 Z M3.5 2.1 L21.9 20.5 L20.5 21.9 L2.1 3.5 Z",
            LucideIconKind.Trash => "F0 M8.5 3 A1 1 0 0 1 9.5 2 H14.5 A1 1 0 0 1 15.5 3 V5 H20.5 V7 H3.5 V5 H8.5 Z M10.5 4 V5 H13.5 V4 Z M5.5 8.5 H18.5 V19.5 A2 2 0 0 1 16.5 21.5 H7.5 A2 2 0 0 1 5.5 19.5 Z M8.5 11 V18.5 H10.5 V11 Z M13.5 11 V18.5 H15.5 V11 Z",
            LucideIconKind.Activity => "F0 M2 11 H5.3 L8.8 2.5 L10.8 2.5 L14.8 17.2 L16.9 11 H22 V13.2 H18.5 L15.2 21.5 L13.2 21.5 L9.2 6.8 L7.1 13.2 H2 Z",
            LucideIconKind.ChevronDown => "F0 M5.3 7.8 L12 14.5 L18.7 7.8 L20.3 9.4 L12 17.7 L3.7 9.4 Z",
            LucideIconKind.Palette => "F0 M12 2 A10 10 0 0 0 2 12 A10 10 0 0 0 12 22 A2.5 2.5 0 0 0 14.5 19.5 C14.5 18.8 14.2 18.2 13.8 17.8 C13.4 17.4 13.8 16.5 14.5 16.5 H16 A6 6 0 0 0 22 10.5 C22 5.8 17.5 2 12 2 Z M6.5 10.5 A1.6 1.6 0 1 0 6.5 13.7 A1.6 1.6 0 1 0 6.5 10.5 Z M9.5 6.2 A1.6 1.6 0 1 0 9.5 9.4 A1.6 1.6 0 1 0 9.5 6.2 Z M14.5 6.2 A1.6 1.6 0 1 0 14.5 9.4 A1.6 1.6 0 1 0 14.5 6.2 Z M17.5 10.5 A1.6 1.6 0 1 0 17.5 13.7 A1.6 1.6 0 1 0 17.5 10.5 Z",
            LucideIconKind.Maximize => "F0 M3 3 H9 V5 H5 V9 H3 Z M15 3 H21 V9 H19 V5 H15 Z M3 15 H5 V19 H9 V21 H3 Z M19 15 H21 V21 H15 V19 H19 Z",
            LucideIconKind.Minimize => "F0 M4 9 H9 V4 H7 V7 H4 Z M20 9 H15 V4 H17 V7 H20 Z M9 15 H4 V17 H7 V20 H9 Z M15 15 H20 V17 H17 V20 H15 Z",
            _ => throw new UnreachableException()
        };
}

