namespace RemoteDesk.Localization.Abstractions;

public interface ICultureFormatter
{
    string FormatDate(DateTimeOffset value);

    string FormatNumber(double value);

    string FormatDuration(TimeSpan duration);

    string FormatByteSize(long bytes);
}
