using RemoteDesk.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Runtime;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Theming.Runtime;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SubscriptionBag : DisposableBase
{
    private readonly List<IDisposable> _subscriptions = [];

    public void SubscribeLocale(ILocalizationService service, Action<LocaleChangedEvent> handler)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(handler);
        _subscriptions.Add(service.Subscribe(handler));
    }

    public void SubscribeTheme(IThemeService service, Action<ThemeChangedEvent> handler)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(handler);
        _subscriptions.Add(service.Subscribe(handler));
    }

    protected override void DisposeManaged()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }
}
