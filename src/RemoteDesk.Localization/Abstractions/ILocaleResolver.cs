namespace RemoteDesk.Localization.Abstractions;

public interface ILocaleResolver
{
    IReadOnlyList<string> BuildFallbackChain(string requestedLanguageCode);
}
