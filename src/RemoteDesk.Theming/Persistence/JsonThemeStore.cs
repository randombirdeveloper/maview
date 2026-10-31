using System.Text.Json;
using RemoteDesk.Theming.Abstractions;

namespace RemoteDesk.Theming.Persistence;

internal sealed class JsonThemeStore(string settingsFilePath) : IThemeStore
{
    public ThemeSelection? TryLoad()
    {
        if (!File.Exists(settingsFilePath))
        {
            return null;
        }

        var map = ReadStringMap(File.ReadAllBytes(settingsFilePath));
        return map.TryGetValue("scheme", out var scheme) && map.TryGetValue("palette", out var palette)
            ? new ThemeSelection(new SchemeId(scheme), new PaletteId(palette))
            : null;
    }

    public void Save(ThemeSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var dir = Path.GetDirectoryName(settingsFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var stream = File.Create(settingsFilePath);
        using var writer = new Utf8JsonWriter(stream);
        writer.WriteStartObject();
        writer.WriteString("scheme", selection.Scheme.Value);
        writer.WriteString("palette", selection.Palette.Value);
        writer.WriteEndObject();
    }

    private static Dictionary<string, string> ReadStringMap(ReadOnlySpan<byte> utf8Json)
    {
        var reader = new Utf8JsonReader(utf8Json);
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        string? prop = null;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                prop = reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.String && prop is not null)
            {
                result[prop] = reader.GetString() ?? string.Empty;
                prop = null;
            }
        }

        return result;
    }
}
