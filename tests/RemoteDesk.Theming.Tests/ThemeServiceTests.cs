using NSubstitute;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Persistence;
using RemoteDesk.Theming.Runtime;
using Shouldly;
using Xunit;

namespace RemoteDesk.Theming.Tests;

public sealed class ThemeServiceTests
{
    [Fact]
    public void Constructor_WhenNoSavedSelection_DefaultsToDarkGrayWithRed()
    {
        var store = Substitute.For<IThemeStore>();
        var service = CreateService(store);

        var current = service.CurrentTheme;

        new ThemeSelection(current.Scheme, current.Palette)
            .ShouldBe(new ThemeSelection(SchemeId.DarkGray, PaletteId.Red));
    }

    [Fact]
    public void Apply_WhenThemeChanged_NotifiesSubscribersOnce()
    {
        var store = Substitute.For<IThemeStore>();
        var service = CreateService(store);
        var count = 0;
        using var subscription = service.Subscribe(_ => count++);

        service.Apply(SchemeId.Light, PaletteId.Blue);
        service.Apply(SchemeId.Light, PaletteId.Blue);

        count.ShouldBe(1);
    }

    [Fact]
    public void Preview_WhenCalled_ReturnsComposedThemeWithoutChangingCurrentTheme()
    {
        var store = Substitute.For<IThemeStore>();
        var service = CreateService(store);

        var preview = service.Preview(SchemeId.Light, PaletteId.Orange);

        preview.Scheme.ShouldBe(SchemeId.Light);
        preview.Palette.ShouldBe(PaletteId.Orange);
        service.CurrentTheme.Scheme.ShouldBe(SchemeId.DarkGray);
        service.CurrentTheme.Palette.ShouldBe(PaletteId.Red);
    }

    [Fact]
    public void JsonThemeStore_WhenSavedAndLoaded_RoundTripsSelection()
    {
        var path = Path.Combine(Path.GetTempPath(), $"remotedesk-theme-{Guid.NewGuid():N}.json");
        try
        {
            var store = new JsonThemeStore(path);
            var expected = new ThemeSelection(SchemeId.Gray, PaletteId.Green);

            store.Save(expected);
            var loaded = store.TryLoad();

            loaded.ShouldBe(expected);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static ThemeService CreateService(IThemeStore store) =>
        new(
            ThemingServiceCollectionExtensions.CreateSchemeFactories(),
            ThemingServiceCollectionExtensions.CreatePaletteFactories(),
            store);
}
