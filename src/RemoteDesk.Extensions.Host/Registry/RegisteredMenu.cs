using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Registry;

public sealed record RegisteredMenu(ExtensionId OwnerId, string MenuId, string LabelKey);
