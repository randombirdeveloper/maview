using RemoteDesk.Domain;

namespace RemoteDesk.Localization.Keys;

public static class ErrorKeys
{
    public static readonly LocaleKey Unexpected = new("errors.general.unexpected");
    public static readonly LocaleKey SessionAlreadyEnded = new("errors.session.already_ended");
    public static readonly LocaleKey ThumbnailMismatch = new("errors.session.thumbnail_mismatch");
    public static readonly LocaleKey PeerUnreachable = new("errors.session.peer_unreachable");
    public static readonly LocaleKey ConsentDenied = new("errors.security.consent_denied");
    public static readonly LocaleKey InvalidPairingCode = new("errors.security.invalid_pairing_code");
    public static readonly LocaleKey PairingLockedOut = new("errors.security.pairing_locked_out");
    public static readonly LocaleKey SelfConnection = new("errors.session.self_connection");
    public static readonly LocaleKey PermissionDenied = new("errors.extensions.permission_denied");
    public static readonly LocaleKey IncompatibleHost = new("errors.extensions.incompatible_host");
    public static readonly LocaleKey ExtensionFaulted = new("errors.extensions.faulted");
}
