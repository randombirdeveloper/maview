using System.Reflection;
using System.Text.RegularExpressions;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Localization.Sources;
using Shouldly;
using Xunit;

namespace RemoteDesk.Localization.Tests;

public sealed partial class LocaleParityTests
{
    private static readonly string[] Modules =
    [
        "common",
        "sessions",
        "settings",
        "theming",
        "security",
        "errors"
    ];

    [Theory]
    [InlineData("common")]
    [InlineData("sessions")]
    [InlineData("settings")]
    [InlineData("theming")]
    [InlineData("security")]
    [InlineData("errors")]
    public void LoadModule_WhenComparingEnglishAndTurkish_HasIdenticalKeySets(string moduleName)
    {
        var source = new JsonFolderLocaleSource(FindLocalesRoot());

        var enKeys = source.LoadModule("en", moduleName).Keys.Order(StringComparer.Ordinal).ToList();
        var trKeys = source.LoadModule("tr", moduleName).Keys.Order(StringComparer.Ordinal).ToList();

        trKeys.ShouldBe(enKeys);
    }

    [Theory]
    [InlineData("common")]
    [InlineData("sessions")]
    [InlineData("settings")]
    [InlineData("theming")]
    [InlineData("security")]
    [InlineData("errors")]
    public void LoadModule_WhenComparingPlaceholders_HasIdenticalPlaceholdersPerKey(string moduleName)
    {
        var source = new JsonFolderLocaleSource(FindLocalesRoot());
        var enMap = source.LoadModule("en", moduleName);
        var trMap = source.LoadModule("tr", moduleName);

        foreach (var (key, enTemplate) in enMap)
        {
            var enPlaceholders = ExtractPlaceholders(enTemplate);
            var trPlaceholders = ExtractPlaceholders(trMap[key]);
            trPlaceholders.ShouldBe(enPlaceholders);
        }
    }

    [Fact]
    public void TypedKeys_WhenCheckedAgainstCatalog_ExistInEnglishCatalog()
    {
        var source = new JsonFolderLocaleSource(FindLocalesRoot());
        var allCatalogKeys = Modules
            .SelectMany(m => source.LoadModule("en", m).Keys)
            .ToHashSet(StringComparer.Ordinal);

        var typedKeys = DiscoverTypedKeys();

        typedKeys.ShouldBeSubsetOf(allCatalogKeys);
    }

    private static HashSet<string> DiscoverTypedKeys()
    {
        var keyTypes = new[]
        {
            typeof(CommonKeys),
            typeof(SessionKeys),
            typeof(SettingsKeys),
            typeof(ThemingKeys),
            typeof(SecurityKeys),
            typeof(ErrorKeys)
        };

        return keyTypes
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(f => f.GetValue(null))
            .OfType<LocaleKey>()
            .Select(k => k.Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static List<string> ExtractPlaceholders(string template)
    {
        var sanitized = PluralSectionRegex().Replace(template, "{${arg}}");
        return NamedTokenRegex().Matches(sanitized)
            .Select(m => m.Groups["name"].Value)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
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

    [GeneratedRegex(
        @"\{(?<arg>\w+)\s*,\s*plural\s*,\s*(?:(?:=\d+|zero|one|two|few|many|other)\s*\{[^}]*\}\s*)+\}",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex PluralSectionRegex();

    [GeneratedRegex(
        @"\{(?<name>\w+)\}",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex NamedTokenRegex();
}
