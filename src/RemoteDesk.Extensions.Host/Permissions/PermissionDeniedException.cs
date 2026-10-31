using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Permissions;

public sealed class PermissionDeniedException : Exception
{
    public PermissionDeniedException()
    {
    }

    public PermissionDeniedException(string? message)
        : base(message)
    {
    }

    public PermissionDeniedException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public PermissionDeniedException(ExtensionId extensionId, ExtensionPermission permission)
        : base($"Extension {extensionId} is not granted permission {permission}.")
    {
        ExtensionId = extensionId;
        Permission = permission;
    }

    public ExtensionId? ExtensionId { get; }

    public ExtensionPermission? Permission { get; }
}
