namespace RemoteDesk.Security.Audit;

public enum AuditAction
{
    ConsentGranted = 0,
    ConsentDenied = 1,
    ConsentRevoked = 2,
    SessionStarted = 3,
    SessionEnded = 4,
    PairingCodeFailed = 5,
    PermissionChanged = 6,
    FileTransferred = 7,
    ClipboardSynchronized = 8
}
