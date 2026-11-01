using System.Text.Json;
using RemoteDesk.Domain;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security.Consent;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class UserPreferencesStore
{
    private readonly string _filePath;
    private readonly UnattendedAccessPolicy _unattendedPolicy;
    private readonly Dictionary<string, bool> _flags = new(StringComparer.Ordinal);
    private readonly HashSet<string> _trustedPeers = new(StringComparer.Ordinal);
    private readonly List<Action> _listeners = [];

    public UserPreferencesStore(string filePath, UnattendedAccessPolicy unattendedPolicy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(unattendedPolicy);
        _filePath = filePath;
        _unattendedPolicy = unattendedPolicy;
        SeedDefaultFlags();
        LoadFromDisk();
        SyncUnattendedPolicy();
        SyncAutostartManifest();
    }

    public IReadOnlyCollection<string> TrustedPeers => _trustedPeers;

    public string AutostartManifestPath =>
        Path.Combine(Path.GetDirectoryName(_filePath) ?? AppContext.BaseDirectory, "autostart-entry.json");

    public bool IsAutostartEnabled => GetFlag(SettingsKeys.SystemAutostart, true);

    public bool IsAutostartRegistered => File.Exists(AutostartManifestPath);

    public bool IsMinimizeToTrayEnabled => GetFlag(SettingsKeys.SystemMinimizeToTray, true);

    public bool IsStartMinimizedEnabled => GetFlag(SettingsKeys.SystemStartMinimized, false);

    public void Subscribe(Action onChanged)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        _listeners.Add(onChanged);
    }

    public bool GetFlag(LocaleKey key, bool fallback = true) =>
        _flags.TryGetValue(key.Value, out var value) ? value : fallback;

    public void SetFlag(LocaleKey key, bool value)
    {
        _flags[key.Value] = value;
        SyncLinkedThumbnailFlags(key, value);
        SyncUnattendedPolicy();
        SaveToDisk();
        NotifyListeners();
    }

    public void ApprovePeer(string peerIdText)
    {
        if (string.IsNullOrWhiteSpace(peerIdText))
        {
            return;
        }

        var normalized = NormalizePeerId(peerIdText);
        _trustedPeers.Add(normalized);
        _unattendedPolicy.ApprovePeer(new PeerId(normalized));
        SyncUnattendedPolicy();
        SaveToDisk();
        NotifyListeners();
    }

    public void RevokePeer(string peerIdText)
    {
        if (string.IsNullOrWhiteSpace(peerIdText))
        {
            return;
        }

        var normalized = NormalizePeerId(peerIdText);
        _trustedPeers.Remove(normalized);
        _unattendedPolicy.RevokePeer(new PeerId(normalized));
        SyncUnattendedPolicy();
        SaveToDisk();
        NotifyListeners();
    }

    public static string NormalizePeerId(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var trimmed = raw.Trim();
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        return digits.Length == 9 ? $"{digits[..3]} {digits[3..6]} {digits[6..9]}" : trimmed;
    }

    private void SyncLinkedThumbnailFlags(LocaleKey key, bool value)
    {
        if (key == CommonKeys.OptionCaptureThumbnail)
        {
            _flags[SettingsKeys.ThumbnailsEnabled.Value] = value;
        }
        else if (key == SettingsKeys.ThumbnailsEnabled)
        {
            _flags[CommonKeys.OptionCaptureThumbnail.Value] = value;
        }
    }

    private void NotifyListeners()
    {
        foreach (var listener in _listeners)
        {
            listener();
        }
    }

    private void SeedDefaultFlags()
    {
        _flags[SettingsKeys.SystemAutostart.Value] = false;
        _flags[SettingsKeys.SystemMinimizeToTray.Value] = true;
        _flags[SettingsKeys.SystemStartMinimized.Value] = false;
        _flags[SettingsKeys.SystemPreventSleep.Value] = true;
        _flags[SettingsKeys.SessionHardwareAccel.Value] = true;
        _flags[SettingsKeys.SessionAdaptiveBitrate.Value] = true;
        _flags[SettingsKeys.ThumbnailsEnabled.Value] = true;
        _flags[SettingsKeys.SessionHighFps.Value] = false;
        _flags[SettingsKeys.SecurityRequireConsent.Value] = true;
        _flags[SettingsKeys.SecurityRequirePairingCode.Value] = true;
        _flags[SettingsKeys.SecurityTrustedPasswordless.Value] = false;
        _flags[SettingsKeys.SecurityRotatePassword.Value] = true;
        _flags[SettingsKeys.SecurityLockOnEnd.Value] = false;
        _flags[SettingsKeys.SecurityAuditLog.Value] = true;
        _flags[CommonKeys.OptionFullControl.Value] = true;
        _flags[CommonKeys.OptionFileTransfer.Value] = true;
        _flags[CommonKeys.OptionClipboardSync.Value] = true;
        _flags[CommonKeys.OptionCaptureThumbnail.Value] = true;
        _flags[CommonKeys.OptionUnattended.Value] = false;
    }

    private void SyncUnattendedPolicy()
    {
        foreach (var peer in _trustedPeers)
        {
            _unattendedPolicy.ApprovePeer(new PeerId(peer));
        }

        var access = GetFlag(CommonKeys.OptionFullControl, true)
            ? SessionAccessLevel.FullControl
            : SessionAccessLevel.ViewOnly;
        _unattendedPolicy.ConfigureConsentPolicy(GetFlag(SettingsKeys.SecurityRequireConsent, true), access);
        _unattendedPolicy.ConfigurePairingPolicy(
            GetFlag(SettingsKeys.SecurityRequirePairingCode, true),
            GetFlag(SettingsKeys.SecurityTrustedPasswordless, true));

        if (GetFlag(CommonKeys.OptionUnattended, false) || !GetFlag(SettingsKeys.SecurityRequireConsent, true))
        {
            _unattendedPolicy.Enable(access);
            return;
        }

        _unattendedPolicy.Disable();
    }

    private void LoadFromDisk()
    {
        if (!File.Exists(_filePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var model = JsonSerializer.Deserialize<PreferencesPayload>(json);
            if (model is null)
            {
                return;
            }

            ApplyLoadedFlags(model.Flags);
            ApplyLoadedPeers(model.TrustedPeers);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            return;
        }
    }

    private void ApplyLoadedFlags(Dictionary<string, bool>? loadedFlags)
    {
        if (loadedFlags is null)
        {
            return;
        }

        foreach (var (key, val) in loadedFlags)
        {
            _flags[key] = val;
        }
    }

    private void ApplyLoadedPeers(string[]? loadedPeers)
    {
        if (loadedPeers is null)
        {
            return;
        }

        _trustedPeers.Clear();
        foreach (var peer in loadedPeers)
        {
            if (!string.IsNullOrWhiteSpace(peer))
            {
                _trustedPeers.Add(peer);
            }
        }
    }

    private void SaveToDisk()
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var payload = new PreferencesPayload(_flags, _trustedPeers.Order(StringComparer.Ordinal).ToArray());
        File.WriteAllText(_filePath, JsonSerializer.Serialize(payload));
        SyncAutostartManifest();
    }

    private void SyncAutostartManifest()
    {
        var manifestPath = AutostartManifestPath;
        if (!IsAutostartEnabled)
        {
            if (File.Exists(manifestPath))
            {
                File.Delete(manifestPath);
            }

            return;
        }

        var dir = Path.GetDirectoryName(manifestPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllText(manifestPath, "{\"Application\":\"Maview\",\"Arguments\":\"--autostart\"}");
    }

    private sealed record PreferencesPayload(Dictionary<string, bool>? Flags, string[]? TrustedPeers);
}
