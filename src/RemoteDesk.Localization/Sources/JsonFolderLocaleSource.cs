using System.Text.Json;
using RemoteDesk.Localization.Abstractions;

namespace RemoteDesk.Localization.Sources;

internal sealed class JsonFolderLocaleSource(string rootDirectory) : ILocaleSource
{
    public IReadOnlyList<LocaleMetadata> DiscoverLanguages()
    {
        if (!Directory.Exists(rootDirectory))
        {
            return [];
        }

        var result = new List<LocaleMetadata>();
        foreach (var dir in Directory.EnumerateDirectories(rootDirectory))
        {
            var meta = TryReadMetadata(Path.Combine(dir, "meta.json"));
            if (meta is not null)
            {
                result.Add(meta);
            }
        }

        return result;
    }

    public IReadOnlyDictionary<string, string> LoadModule(string languageCode, string moduleName)
    {
        var filePath = Path.Combine(rootDirectory, languageCode, $"{moduleName}.json");
        if (!File.Exists(filePath))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        var bytes = File.ReadAllBytes(filePath);
        return ParseFlatStringMap(bytes);
    }

    private static LocaleMetadata? TryReadMetadata(string metaPath)
    {
        if (!File.Exists(metaPath))
        {
            return null;
        }

        var map = ParseFlatStringMap(File.ReadAllBytes(metaPath));
        if (!map.TryGetValue("code", out var code) || !map.TryGetValue("nativeName", out var nativeName))
        {
            return null;
        }

        var direction = map.TryGetValue("direction", out var dir) &&
            string.Equals(dir, "rtl", StringComparison.OrdinalIgnoreCase)
            ? TextDirection.RightToLeft
            : TextDirection.LeftToRight;
        return new LocaleMetadata(code, nativeName, direction);
    }

    private static Dictionary<string, string> ParseFlatStringMap(ReadOnlySpan<byte> utf8Json)
    {
        var reader = new Utf8JsonReader(utf8Json);
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        string? currentProperty = null;

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                currentProperty = reader.GetString();
            }
            else if (reader.TokenType == JsonTokenType.String && currentProperty is not null)
            {
                entries[currentProperty] = reader.GetString() ?? string.Empty;
                currentProperty = null;
            }
        }

        return entries;
    }
}
