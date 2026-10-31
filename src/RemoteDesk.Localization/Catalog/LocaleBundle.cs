using System.Collections.Frozen;

namespace RemoteDesk.Localization.Catalog;

internal sealed class LocaleBundle
{
    private readonly FrozenDictionary<string, string> _entries;

    public LocaleBundle(string moduleName, IReadOnlyDictionary<string, string> entries)
    {
        ModuleName = moduleName;
        _entries = entries.ToFrozenDictionary(StringComparer.Ordinal);
    }

    public string ModuleName { get; }

    public string? TryGet(string key) =>
        _entries.GetValueOrDefault(key);
}
