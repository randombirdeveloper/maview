using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Palettes;

public sealed record PaletteColorSet(
    ThemeColor Primary,
    ThemeColor PrimaryHover,
    ThemeColor PrimaryPressed,
    ThemeColor PrimarySubtle,
    ThemeColor OnPrimary);
