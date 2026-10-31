using RemoteDesk.Domain;

namespace RemoteDesk.Localization.Abstractions;

public interface ILocalizer
{
    string this[LocaleKey key] { get; }

    string Format(LocaleKey key, IReadOnlyDictionary<string, object?> arguments);
}
