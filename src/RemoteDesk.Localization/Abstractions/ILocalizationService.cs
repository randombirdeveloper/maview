using RemoteDesk.Localization.Runtime;

namespace RemoteDesk.Localization.Abstractions;

public interface ILocalizationService : ILocalizer
{
    string CurrentLanguage { get; }

    IReadOnlyList<LocaleMetadata> AvailableLanguages { get; }

    IDisposable Subscribe(Action<LocaleChangedEvent> listener);

    void SwitchLanguage(string languageCode);
}
