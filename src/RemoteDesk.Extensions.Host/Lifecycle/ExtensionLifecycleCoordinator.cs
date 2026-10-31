using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Lifecycle;

internal sealed class ExtensionLifecycleCoordinator
{
    private readonly Dictionary<ExtensionId, ExtensionState> _states = [];

    public ExtensionState GetState(ExtensionId id) =>
        _states.GetValueOrDefault(id, ExtensionState.None);

    public void RegisterDiscovered(ExtensionId id) =>
        _states[id] = ExtensionState.Disabled;

    public void TransitionTo(ExtensionId id, ExtensionState next)
    {
        var current = GetState(id);
        if (!IsValidTransition(current, next))
        {
            throw new InvalidOperationException(
                $"Invalid extension state transition for {id}: {current} -> {next}.");
        }

        _states[id] = next;
    }

    private static bool IsValidTransition(ExtensionState current, ExtensionState next) =>
        (current, next) switch
        {
            (ExtensionState.None, ExtensionState.Disabled) => true,
            (ExtensionState.Discovered, ExtensionState.Validated) => true,
            (ExtensionState.Validated, ExtensionState.Disabled) => true,
            (ExtensionState.Disabled, ExtensionState.Loading) => true,
            (ExtensionState.Loading, ExtensionState.Active) => true,
            (ExtensionState.Loading, ExtensionState.Faulted) => true,
            (ExtensionState.Active, ExtensionState.Unloading) => true,
            (ExtensionState.Active, ExtensionState.Faulted) => true,
            (ExtensionState.Unloading, ExtensionState.Disabled) => true,
            (ExtensionState.Faulted, ExtensionState.Disabled) => true,
            _ => false
        };
}
