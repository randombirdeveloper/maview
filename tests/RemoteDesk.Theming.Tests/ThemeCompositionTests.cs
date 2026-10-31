using RemoteDesk.Theming.Composition;
using RemoteDesk.Theming.Tokens;
using Shouldly;
using Xunit;

namespace RemoteDesk.Theming.Tests;

public sealed class ThemeCompositionTests
{
    public static TheoryData<int, int> AllTwentyCombinations
    {
        get
        {
            var data = new TheoryData<int, int>();
            for (var s = 0; s < 4; s++)
            {
                for (var p = 0; p < 5; p++)
                {
                    data.Add(s, p);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(AllTwentyCombinations))]
    public void Compose_WhenAnySchemeCombinedWithAnyPalette_DefinesEveryTokenAndPassesContrast(
        int schemeIndex,
        int paletteIndex)
    {
        var scheme = ThemingServiceCollectionExtensions.CreateSchemeFactories()[schemeIndex]();
        var palette = ThemingServiceCollectionExtensions.CreatePaletteFactories()[paletteIndex]();

        var definition = ThemeComposer.Compose(scheme, palette);

        var expectedTokens = Enum.GetValues<ThemeToken>().Where(t => t != ThemeToken.None).ToList();
        definition.Tokens.Keys.Order().ShouldBe(expectedTokens.Order());
    }

    [Theory]
    [MemberData(nameof(AllTwentyCombinations))]
    public void CalculateContrastRatio_ForAllTwentyThemes_MeetsMinimumTextContrast(
        int schemeIndex,
        int paletteIndex)
    {
        var scheme = ThemingServiceCollectionExtensions.CreateSchemeFactories()[schemeIndex]();
        var palette = ThemingServiceCollectionExtensions.CreatePaletteFactories()[paletteIndex]();
        var definition = ThemeComposer.Compose(scheme, palette);

        var surfaceRatio = ContrastValidator.CalculateContrastRatio(
            definition.GetColor(ThemeToken.TextPrimary),
            definition.GetColor(ThemeToken.Surface));
        var primaryRatio = ContrastValidator.CalculateContrastRatio(
            definition.GetColor(ThemeToken.OnPrimary),
            definition.GetColor(ThemeToken.Primary));

        Math.Min(surfaceRatio, primaryRatio).ShouldBeGreaterThanOrEqualTo(ContrastValidator.MinimumTextContrastRatio);
    }
}
