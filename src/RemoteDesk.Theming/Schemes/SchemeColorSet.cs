using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Schemes;

public sealed record SchemeColorSet(
    ThemeColor Background,
    ThemeColor Surface,
    ThemeColor SurfaceElevated,
    ThemeColor Border,
    ThemeColor TextPrimary,
    ThemeColor TextSecondary,
    ThemeColor TextDisabled);
