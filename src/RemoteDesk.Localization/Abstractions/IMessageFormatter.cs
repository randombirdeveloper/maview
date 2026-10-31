using System.Globalization;

namespace RemoteDesk.Localization.Abstractions;

public interface IMessageFormatter
{
    string Format(string messagePattern, IReadOnlyDictionary<string, object?> arguments, CultureInfo culture);
}
