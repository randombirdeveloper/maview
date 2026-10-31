using RemoteDesk.Domain;

namespace RemoteDesk.Desktop.ViewModels;

internal sealed record SessionListItemViewModel(
    SessionId SessionId,
    string PeerDisplayName,
    string FormattedDate,
    string FormattedDuration,
    ThumbnailRef? Thumbnail);
