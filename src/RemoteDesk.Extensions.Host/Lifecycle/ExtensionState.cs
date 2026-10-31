namespace RemoteDesk.Extensions.Host.Lifecycle;

public enum ExtensionState
{
    None = 0,
    Discovered = 1,
    Validated = 2,
    Disabled = 3,
    Loading = 4,
    Active = 5,
    Unloading = 6,
    Faulted = 7
}
