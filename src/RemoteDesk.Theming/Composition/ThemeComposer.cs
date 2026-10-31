using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Tokens;

namespace RemoteDesk.Theming.Composition;

internal sealed class ThemeComposer
{
    public static ThemeDefinition Compose(IBackgroundScheme scheme, IPrimaryPalette palette)
    {
        ArgumentNullException.ThrowIfNull(scheme);
        ArgumentNullException.ThrowIfNull(palette);

        var combined = new Dictionary<ThemeToken, ThemeColor>();
        foreach (var (token, color) in scheme.ResolveTokens())
        {
            combined[token] = color;
        }

        foreach (var (token, color) in palette.ResolveTokens())
        {
            combined[token] = color;
        }

        var definition = new ThemeDefinition(scheme.Id, palette.Id, combined);
        ContrastValidator.Validate(definition);
        return definition;
    }
}
