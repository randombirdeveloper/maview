using RemoteDesk.Localization.Abstractions;

namespace RemoteDesk.Localization.Resolution;

internal sealed class FallbackChain : ILocaleResolver
{
    private const string DefaultFallback = "en";

    public IReadOnlyList<string> BuildFallbackChain(string requestedLanguageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedLanguageCode);
        var list = new List<string>(3);
        AddUnique(list, requestedLanguageCode);

        var dashIndex = requestedLanguageCode.IndexOf('-', StringComparison.Ordinal);
        if (dashIndex > 0)
        {
            AddUnique(list, requestedLanguageCode[..dashIndex]);
        }

        AddUnique(list, DefaultFallback);
        return list;
    }

    private static void AddUnique(List<string> items, string candidate)
    {
        if (!items.Contains(candidate, StringComparer.OrdinalIgnoreCase))
        {
            items.Add(candidate);
        }
    }
}
