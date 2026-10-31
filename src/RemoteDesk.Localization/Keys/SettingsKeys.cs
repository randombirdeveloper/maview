using RemoteDesk.Domain;

namespace RemoteDesk.Localization.Keys;

public static class SettingsKeys
{
    public static readonly LocaleKey Title = new("settings.title");
    public static readonly LocaleKey Subtitle = new("settings.subtitle");
    public static readonly LocaleKey LanguageLabel = new("settings.language.label");
    public static readonly LocaleKey LanguageDesc = new("settings.language.desc");
    public static readonly LocaleKey ThemeStudioButton = new("settings.theme.studio_button");
    public static readonly LocaleKey ThemeStudioTitle = new("settings.theme.studio_title");
    public static readonly LocaleKey ThemeStudioSubtitle = new("settings.theme.studio_subtitle");
    public static readonly LocaleKey ThemeSchemeLabel = new("settings.theme.scheme_label");
    public static readonly LocaleKey ThemePaletteLabel = new("settings.theme.palette_label");
    public static readonly LocaleKey SectionSystem = new("settings.section.system");
    public static readonly LocaleKey SystemAutostart = new("settings.system.autostart");
    public static readonly LocaleKey SystemMinimizeToTray = new("settings.system.minimize_to_tray");
    public static readonly LocaleKey SystemStartMinimized = new("settings.system.start_minimized");
    public static readonly LocaleKey SystemPreventSleep = new("settings.system.prevent_sleep");
    public static readonly LocaleKey SectionPerformance = new("settings.section.performance");
    public static readonly LocaleKey SessionHardwareAccel = new("settings.session.hardware_accel");
    public static readonly LocaleKey SessionAdaptiveBitrate = new("settings.session.adaptive_bitrate");
    public static readonly LocaleKey ThumbnailsEnabled = new("settings.thumbnails.enabled");
    public static readonly LocaleKey SessionHighFps = new("settings.session.high_fps");
    public static readonly LocaleKey SectionSecurity = new("settings.section.security");
    public static readonly LocaleKey SecurityRequireConsent = new("settings.security.require_consent");
    public static readonly LocaleKey SecurityRequirePairingCode = new("settings.security.require_pairing_code");
    public static readonly LocaleKey SecurityTrustedPasswordless = new("settings.security.trusted_passwordless");
    public static readonly LocaleKey SecurityRotatePassword = new("settings.security.rotate_password");
    public static readonly LocaleKey SecurityLockOnEnd = new("settings.security.lock_on_end");
    public static readonly LocaleKey SecurityAuditLog = new("settings.security.audit_log");
}
