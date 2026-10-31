using RemoteDesk.Domain;

namespace RemoteDesk.Localization.Keys;

public static class SecurityKeys
{
    public static readonly LocaleKey ConsentPrompt = new("security.consent.prompt");
    public static readonly LocaleKey ConsentDeny = new("security.consent.deny");
    public static readonly LocaleKey IndicatorActive = new("security.indicator.active");
    public static readonly LocaleKey PermissionsPrompt = new("security.permissions.prompt");
    public static readonly LocaleKey WorkspaceTitle = new("security.workspace.title");
    public static readonly LocaleKey WorkspaceSubtitle = new("security.workspace.subtitle");
    public static readonly LocaleKey UnattendedCardTitle = new("security.unattended.title");
    public static readonly LocaleKey UnattendedCardDesc = new("security.unattended.desc");
    public static readonly LocaleKey UnattendedPeerInput = new("security.unattended.peer_input");
    public static readonly LocaleKey UnattendedAddPeer = new("security.unattended.add_peer");
    public static readonly LocaleKey AccessFullControl = new("security.access.full_control");
    public static readonly LocaleKey AccessViewOnly = new("security.access.view_only");
    public static readonly LocaleKey ExtensionsCardTitle = new("security.extensions.title");
    public static readonly LocaleKey ExtensionsCardDesc = new("security.extensions.desc");
    public static readonly LocaleKey ExtensionLoadAction = new("security.extensions.load");
    public static readonly LocaleKey ExtensionUnloadAction = new("security.extensions.unload");
    public static readonly LocaleKey ExtensionStateActive = new("security.extensions.state_active");
    public static readonly LocaleKey ExtensionStateDisabled = new("security.extensions.state_disabled");
    public static readonly LocaleKey AuditCardTitle = new("security.audit.title");
    public static readonly LocaleKey AuditCardDesc = new("security.audit.desc");
    public static readonly LocaleKey AuditEmpty = new("security.audit.empty");
    public static readonly LocaleKey AuditRefreshAction = new("security.audit.refresh");
}
