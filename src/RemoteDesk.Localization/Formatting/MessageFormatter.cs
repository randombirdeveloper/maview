using System.Globalization;
using System.Text.RegularExpressions;
using RemoteDesk.Localization.Abstractions;

namespace RemoteDesk.Localization.Formatting;

internal sealed partial class MessageFormatter : IMessageFormatter
{
    public string Format(string messagePattern, IReadOnlyDictionary<string, object?> arguments, CultureInfo culture)
    {
        var afterPlurals = ReplacePlurals(messagePattern, arguments, culture);
        return ReplaceNamedPlaceholders(afterPlurals, arguments, culture);
    }

    private static string ReplacePlurals(
        string messagePattern,
        IReadOnlyDictionary<string, object?> arguments,
        CultureInfo culture) =>
        PluralBlockRegex().Replace(messagePattern, match => EvaluatePluralMatch(match, arguments, culture));

    private static string EvaluatePluralMatch(
        Match match,
        IReadOnlyDictionary<string, object?> arguments,
        CultureInfo culture)
    {
        var argName = match.Groups["arg"].Value;
        var clausesBody = match.Groups["clauses"].Value;
        var count = ExtractNumericValue(arguments, argName);
        var clauses = ParsePluralClauses(clausesBody);
        var chosen = SelectClause(clauses, count);
        return chosen.Replace("#", count.ToString(culture), StringComparison.Ordinal);
    }

    private static double ExtractNumericValue(IReadOnlyDictionary<string, object?> arguments, string key) =>
        arguments.TryGetValue(key, out var raw) && raw is not null
            ? Convert.ToDouble(raw, CultureInfo.InvariantCulture)
            : 0d;

    private static Dictionary<string, string> ParsePluralClauses(string body)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match item in PluralClauseRegex().Matches(body))
        {
            map[item.Groups["selector"].Value] = item.Groups["text"].Value;
        }

        return map;
    }

    private static string SelectClause(Dictionary<string, string> clauses, double count)
    {
        var exactKey = $"={count.ToString(CultureInfo.InvariantCulture)}";
        if (clauses.TryGetValue(exactKey, out var exact))
        {
            return exact;
        }

        if (Math.Abs(count - 1d) < double.Epsilon && clauses.TryGetValue("one", out var one))
        {
            return one;
        }

        return clauses.GetValueOrDefault("other") ?? string.Empty;
    }

    private static string ReplaceNamedPlaceholders(
        string text,
        IReadOnlyDictionary<string, object?> arguments,
        CultureInfo culture) =>
        PlaceholderRegex().Replace(text, match =>
        {
            var name = match.Groups["name"].Value;
            return arguments.TryGetValue(name, out var val) && val is not null
                ? Convert.ToString(val, culture) ?? string.Empty
                : match.Value;
        });

    [GeneratedRegex(
        @"\{(?<arg>\w+)\s*,\s*plural\s*,\s*(?<clauses>(?:(?:=\d+|zero|one|two|few|many|other)\s*\{[^}]*\}\s*)+)\}",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex PluralBlockRegex();

    [GeneratedRegex(
        @"(?<selector>=?\w+)\s*\{(?<text>[^}]*)\}",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex PluralClauseRegex();

    [GeneratedRegex(
        @"\{(?<name>\w+)\}",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex PlaceholderRegex();
}
