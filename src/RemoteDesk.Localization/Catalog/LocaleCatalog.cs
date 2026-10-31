using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;

namespace RemoteDesk.Localization.Catalog;

internal sealed class LocaleCatalog(ILocaleSource source) : ILocaleCatalog
{
    private readonly Dictionary<string, Dictionary<string, LocaleBundle>> _bundlesByLanguage =
        new(StringComparer.OrdinalIgnoreCase);

    public string? TryGetTemplate(string languageCode, LocaleKey key)
    {
        var moduleName = ExtractModuleName(key.Value);
        var bundle = GetOrLoadBundle(languageCode, moduleName);
        return bundle?.TryGet(key.Value);
    }

    public void RegisterBundle(string languageCode, string moduleName, IReadOnlyDictionary<string, string> entries)
    {
        var modules = GetOrCreateLanguageMap(languageCode);
        modules[moduleName] = new LocaleBundle(moduleName, entries);
    }

    public void UnregisterModule(string moduleName)
    {
        foreach (var modules in _bundlesByLanguage.Values)
        {
            modules.Remove(moduleName);
        }
    }

    public void RetainOnlyLanguages(IReadOnlySet<string> activeLanguages)
    {
        var toRemove = _bundlesByLanguage.Keys
            .Where(lang => !activeLanguages.Contains(lang))
            .ToList();

        foreach (var lang in toRemove)
        {
            _bundlesByLanguage.Remove(lang);
        }
    }

    private LocaleBundle? GetOrLoadBundle(string languageCode, string moduleName)
    {
        var modules = GetOrCreateLanguageMap(languageCode);
        if (modules.TryGetValue(moduleName, out var existing))
        {
            return existing;
        }

        var loaded = source.LoadModule(languageCode, moduleName);
        if (loaded.Count == 0)
        {
            return null;
        }

        var bundle = new LocaleBundle(moduleName, loaded);
        modules[moduleName] = bundle;
        return bundle;
    }

    private Dictionary<string, LocaleBundle> GetOrCreateLanguageMap(string languageCode)
    {
        if (!_bundlesByLanguage.TryGetValue(languageCode, out var modules))
        {
            modules = new Dictionary<string, LocaleBundle>(StringComparer.OrdinalIgnoreCase);
            _bundlesByLanguage[languageCode] = modules;
        }

        return modules;
    }

    private static string ExtractModuleName(string key)
    {
        var dotIndex = key.IndexOf('.', StringComparison.Ordinal);
        return dotIndex > 0 ? key[..dotIndex] : key;
    }
}
