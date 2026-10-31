using RemoteDesk.Domain;
using RemoteDesk.Localization.Catalog;
using RemoteDesk.Localization.Formatting;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Localization.Resolution;
using RemoteDesk.Localization.Runtime;
using RemoteDesk.Localization.Sources;
using Shouldly;
using Xunit;

namespace RemoteDesk.Localization.Tests;

public sealed class LocalizationServiceTests
{
    [Fact]
    public void Indexer_WhenSwitchedToTurkish_ReturnsTurkishTranslation()
    {
        var service = CreateService();

        service.SwitchLanguage("tr");

        service[SessionKeys.ListTitle].ShouldBe("Oturum geçmişi");
    }

    [Theory]
    [InlineData("en", 0, "No sessions")]
    [InlineData("en", 1, "1 session")]
    [InlineData("en", 4, "4 sessions")]
    [InlineData("tr", 0, "Oturum yok")]
    [InlineData("tr", 1, "1 oturum")]
    [InlineData("tr", 4, "4 oturum")]
    public void Format_WhenPluralEvaluated_UsesLanguagePluralRules(string language, int count, string expected)
    {
        var service = CreateService();
        service.SwitchLanguage(language);
        var args = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["count"] = count
        };

        var formatted = service.Format(SessionKeys.Count, args);

        formatted.ShouldBe(expected);
    }

    [Fact]
    public void Indexer_WhenRegionalLanguageRequested_FallsBackToBaseLanguage()
    {
        var service = CreateService();

        service.SwitchLanguage("tr-TR");

        service[SessionKeys.ListEmpty].ShouldBe("Henüz oturum yok");
    }

    [Fact]
    public void Indexer_WhenKeyMissingInActiveLanguage_FallsBackToEnglish()
    {
        var source = new JsonFolderLocaleSource(FindLocalesRoot());
        var catalog = new LocaleCatalog(source);
        var customKey = new LocaleKey("custom.greeting");
        catalog.RegisterBundle("en", "custom", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [customKey.Value] = "Welcome"
        });
        var service = new LocalizationService(catalog, source, new FallbackChain(), new MessageFormatter());
        service.SwitchLanguage("tr");

        var text = service[customKey];

        text.ShouldBe("Welcome");
    }

    [Fact]
    public void SwitchLanguage_WhenChanged_NotifiesSubscribersOnce()
    {
        var service = CreateService();
        var notifications = 0;
        using var subscription = service.Subscribe(_ => notifications++);

        service.SwitchLanguage("tr");
        service.SwitchLanguage("tr");

        notifications.ShouldBe(1);
    }

    [Fact]
    public void CultureFormatter_WhenFormattingDurationInTurkish_UsesTurkishTemplate()
    {
        var service = CreateService();
        service.SwitchLanguage("tr");
        var formatter = new CultureFormatter(service);

        var formatted = formatter.FormatDuration(TimeSpan.FromMinutes(12));

        formatted.ShouldBe("12 dk");
    }

    private static LocalizationService CreateService()
    {
        var source = new JsonFolderLocaleSource(FindLocalesRoot());
        var catalog = new LocaleCatalog(source);
        return new LocalizationService(catalog, source, new FallbackChain(), new MessageFormatter());
    }

    private static string FindLocalesRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        var root = current?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        return Path.Combine(root, "locales");
    }
}
