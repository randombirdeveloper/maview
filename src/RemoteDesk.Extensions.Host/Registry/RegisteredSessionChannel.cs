using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Registry;

public sealed record RegisteredSessionChannel(ExtensionId OwnerId, string ChannelName);
