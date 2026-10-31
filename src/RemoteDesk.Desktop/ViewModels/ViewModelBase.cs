using System.ComponentModel;
using System.Runtime.CompilerServices;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Runtime;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Runtime;

namespace RemoteDesk.Desktop.ViewModels;

internal abstract class ViewModelBase : DisposableBase, INotifyPropertyChanged
{
    private readonly SubscriptionBag _subscriptions = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void SubscribeLocale(ILocalizationService service, Action<LocaleChangedEvent> handler) =>
        _subscriptions.SubscribeLocale(service, handler);

    protected void SubscribeTheme(IThemeService service, Action<ThemeChangedEvent> handler) =>
        _subscriptions.SubscribeTheme(service, handler);

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscriptions.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void DisposeManaged()
    {
    }
}
