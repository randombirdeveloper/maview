namespace RemoteDesk.Theming.Abstractions;

public interface IThemeStore
{
    ThemeSelection? TryLoad();

    void Save(ThemeSelection selection);
}
