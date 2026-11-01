using System.Text;
using System.Text.Json;

namespace RemoteDesk.Security.Audit;

internal sealed class FileAuditLog(string filePath) : IAuditLog
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly Lock _sync = new();

    public Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var dto = AuditEntryDto.FromEntry(entry);
        var line = JsonSerializer.Serialize(dto, SerializerOptions) + Environment.NewLine;
        lock (_sync)
        {
            using var stream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite, 4096);
            using var writer = new StreamWriter(stream, Encoding.UTF8);
            writer.Write(line);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AuditEntry>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return Task.FromResult<IReadOnlyList<AuditEntry>>([]);
        }

        var lines = ReadAllLinesShared(filePath);
        var results = new List<AuditEntry>(lines.Length);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var dto = JsonSerializer.Deserialize<AuditEntryDto>(line, SerializerOptions);
                if (dto is not null)
                {
                    results.Add(dto.ToEntry());
                }
            }
            catch (JsonException)
            {
            }
        }

        return Task.FromResult<IReadOnlyList<AuditEntry>>(results);
    }

    private static string[] ReadAllLinesShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var list = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            list.Add(line);
        }

        return [.. list];
    }
}
