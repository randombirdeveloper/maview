using RemoteDesk.Domain;

namespace RemoteDesk.Localization.Abstractions;

public interface ILocaleCatalog
{
    string? TryGetTemplate(string languageCode, LocaleKey key);

    void RegisterBundle(string languageCode, string moduleName, IReadOnlyDictionary<string, string> entries);

    void UnregisterModule(string moduleName);

    void RetainOnlyLanguages(IReadOnlySet<string> activeLanguages);
}
