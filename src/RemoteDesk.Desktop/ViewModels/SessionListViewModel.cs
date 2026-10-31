using RemoteDesk.Domain;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Sessions.Abstractions;

namespace RemoteDesk.Desktop.ViewModels;

internal sealed class SessionListViewModel : ViewModelBase
{
    private readonly ISessionCatalog _catalog;
    private readonly ILocalizationService _localization;
    private readonly ICultureFormatter _formatter;
    private readonly Dictionary<SessionId, SessionListItemViewModel> _itemsById = [];
    private List<SessionListItemViewModel> _orderedItems = [];

    public SessionListViewModel(
        ISessionCatalog catalog,
        ILocalizationService localization,
        ICultureFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(formatter);
        _catalog = catalog;
        _localization = localization;
        _formatter = formatter;
        SubscribeLocale(localization, _ => OnPropertyChanged(nameof(Title)));
    }

    public string Title => _localization[SessionKeys.ListTitle];

    public IReadOnlyList<SessionListItemViewModel> Items => _orderedItems;

    public SessionListItemViewModel? FindById(SessionId sessionId) =>
        _itemsById.GetValueOrDefault(sessionId);

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var sessions = await _catalog.ListAsync(cancellationToken).ConfigureAwait(false);
        _itemsById.Clear();
        _orderedItems = sessions.Select(MapItem).ToList();
        foreach (var item in _orderedItems)
        {
            _itemsById[item.SessionId] = item;
        }

        OnPropertyChanged(nameof(Items));
    }

    private SessionListItemViewModel MapItem(SessionRecord session)
    {
        var duration = (session.EndedAt ?? session.StartedAt) - session.StartedAt;
        return new SessionListItemViewModel(
            session.Id,
            session.Peer.Name.Value,
            _formatter.FormatDate(session.StartedAt),
            _formatter.FormatDuration(duration),
            session.Thumbnail);
    }
}
