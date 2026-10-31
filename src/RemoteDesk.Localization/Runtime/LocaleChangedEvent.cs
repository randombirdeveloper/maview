namespace RemoteDesk.Localization.Runtime;

public sealed record LocaleChangedEvent(string PreviousLanguage, string CurrentLanguage);
