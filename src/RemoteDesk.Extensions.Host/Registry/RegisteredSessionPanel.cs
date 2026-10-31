using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Registry;

public sealed record RegisteredSessionPanel(ExtensionId OwnerId, string PanelId, string TitleKey);
