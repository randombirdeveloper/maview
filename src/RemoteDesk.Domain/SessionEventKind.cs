namespace RemoteDesk.Domain;

public enum SessionEventKind
{
    None = 0,
    Started = 1,
    ConsentGranted = 2,
    ConsentRevoked = 3,
    PermissionChanged = 4,
    Ended = 5
}
