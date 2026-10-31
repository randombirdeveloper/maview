using System.Globalization;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;

namespace RemoteDesk.Localization.Formatting;

internal sealed class CultureFormatter(ILocalizationService localizationService) : ICultureFormatter
{
    private const long OneKilobyte = 1024;
    private const long OneMegabyte = 1024 * 1024;

    public string FormatDate(DateTimeOffset value) =>
        value.ToString("d", ResolveCulture());

    public string FormatNumber(double value) =>
        value.ToString("N", ResolveCulture());

    public string FormatDuration(TimeSpan duration)
    {
        var totalMinutes = (int)Math.Max(0, Math.Round(duration.TotalMinutes));
        var args = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["minutes"] = totalMinutes.ToString(ResolveCulture())
        };
        return localizationService.Format(SessionKeys.Duration, args);
    }

    public string FormatByteSize(long bytes)
    {
        var culture = ResolveCulture();
        if (bytes >= OneMegabyte)
        {
            var mb = (bytes / (double)OneMegabyte).ToString("0.#", culture);
            return FormatUnit(CommonKeys.UnitMegabytes, mb);
        }

        if (bytes >= OneKilobyte)
        {
            var kb = (bytes / (double)OneKilobyte).ToString("0.#", culture);
            return FormatUnit(CommonKeys.UnitKilobytes, kb);
        }

        return FormatUnit(CommonKeys.UnitBytes, bytes.ToString(culture));
    }

    private string FormatUnit(RemoteDesk.Domain.LocaleKey key, string formattedSize)
    {
        var args = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["size"] = formattedSize
        };
        return localizationService.Format(key, args);
    }

    private CultureInfo ResolveCulture() =>
        CultureInfo.GetCultureInfo(localizationService.CurrentLanguage);
}
