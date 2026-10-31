using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Abstractions;

public interface IBackgroundScheme
{
    SchemeId Id { get; }

    IReadOnlyDictionary<ThemeToken, ThemeColor> ResolveTokens();
}
