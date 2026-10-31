namespace RemoteDesk.Localization.Abstractions;

public interface ILocaleSource
{
    IReadOnlyList<LocaleMetadata> DiscoverLanguages();

    IReadOnlyDictionary<string, string> LoadModule(string languageCode, string moduleName);
}
