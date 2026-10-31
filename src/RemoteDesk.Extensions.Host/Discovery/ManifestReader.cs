using System.Text.Json;
using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Discovery;

internal sealed class ManifestReader
{
    public static ExtensionManifest ReadFromFile(string manifestPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestPath);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var root = doc.RootElement;
        var id = new ExtensionId(ReadRequiredString(root, "id"));
        var version = ReadRequiredString(root, "version");
        var minHostVersion = ReadRequiredString(root, "minHostVersion");
        var entryAssembly = ReadRequiredString(root, "entryAssembly");
        var entryType = ReadRequiredString(root, "entryType");
        var permissions = ReadPermissions(root);
        var dependencies = ReadDependencies(root);
        return new ExtensionManifest(
            id,
            version,
            minHostVersion,
            entryAssembly,
            entryType,
            permissions,
            dependencies);
    }

    private static string ReadRequiredString(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString() ?? throw new InvalidDataException($"Empty {propertyName}.");
        }

        throw new InvalidDataException($"Missing required manifest property: {propertyName}.");
    }

    private static List<ExtensionPermission> ReadPermissions(JsonElement root)
    {
        var list = new List<ExtensionPermission>();
        if (!root.TryGetProperty("permissions", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        var count = arr.GetArrayLength();
        for (var i = 0; i < count; i++)
        {
            list.Add(new ExtensionPermission(arr[i].GetString() ?? string.Empty));
        }

        return list;
    }

    private static List<ExtensionId> ReadDependencies(JsonElement root)
    {
        var list = new List<ExtensionId>();
        if (!root.TryGetProperty("dependencies", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        var count = arr.GetArrayLength();
        for (var i = 0; i < count; i++)
        {
            list.Add(new ExtensionId(arr[i].GetString() ?? string.Empty));
        }

        return list;
    }
}
