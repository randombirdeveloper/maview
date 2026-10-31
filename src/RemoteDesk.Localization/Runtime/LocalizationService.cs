using System.Collections.Frozen;
using System.Globalization;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;

namespace RemoteDesk.Localization.Runtime;

internal sealed class LocalizationService : ILocalizationService
{
    private static readonly FrozenDictionary<string, object?> EmptyArguments =
        new Dictionary<string, object?>(StringComparer.Ordinal).ToFrozenDictionary();

    private readonly ILocaleCatalog _catalog;
    private readonly ILocaleSource _source;
    private readonly ILocaleResolver _resolver;
    private readonly IMessageFormatter _formatter;
    private readonly List<Action<LocaleChangedEvent>> _listeners = [];

    public LocalizationService(
        ILocaleCatalog catalog,
        ILocaleSource source,
        ILocaleResolver resolver,
        IMessageFormatter formatter)
    {
        _catalog = catalog;
        _source = source;
        _resolver = resolver;
        _formatter = formatter;
        CurrentLanguage = "en";
    }

    public string CurrentLanguage { get; private set; }

    public IReadOnlyList<LocaleMetadata> AvailableLanguages => _source.DiscoverLanguages();

    public string this[LocaleKey key] => Format(key, EmptyArguments);

    public IDisposable Subscribe(Action<LocaleChangedEvent> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _listeners.Add(listener);
        return new LocaleSubscription(() => _listeners.Remove(listener));
    }

    public string Format(LocaleKey key, IReadOnlyDictionary<string, object?> arguments)
    {
        var pattern = ResolveTemplate(key);
        var culture = CultureInfo.GetCultureInfo(CurrentLanguage);
        return _formatter.Format(pattern, arguments, culture);
    }

    public void SwitchLanguage(string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        if (string.Equals(CurrentLanguage, languageCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var previous = CurrentLanguage;
        CurrentLanguage = languageCode;
        var activeSet = _resolver.BuildFallbackChain(languageCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _catalog.RetainOnlyLanguages(activeSet);
        NotifyListeners(new LocaleChangedEvent(previous, languageCode));
    }

    private void NotifyListeners(LocaleChangedEvent changeEvent)
    {
        foreach (var listener in _listeners.ToArray())
        {
            listener(changeEvent);
        }
    }

    private string ResolveTemplate(LocaleKey key)
    {
        foreach (var candidate in _resolver.BuildFallbackChain(CurrentLanguage))
        {
            var pattern = _catalog.TryGetTemplate(candidate, key);
            if (pattern is not null)
            {
                return pattern;
            }
        }

        return key.Value;
    }
}
