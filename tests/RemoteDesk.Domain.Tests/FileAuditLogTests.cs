using RemoteDesk.Security.Audit;
using Shouldly;
using Xunit;

namespace RemoteDesk.Domain.Tests;

public sealed class FileAuditLogTests : IDisposable
{
    private readonly string _tempFile = Path.Combine(Path.GetTempPath(), $"audit-test-{Guid.NewGuid():N}.jsonl");

    [Fact]
    public async Task WriteAsync_And_ReadAllAsync_PreservesPeerIdAndSessionId()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new FileAuditLog(_tempFile);
        var sessionId = SessionId.CreateNew();
        var peerId = new PeerId("739 104 825");
        var now = DateTimeOffset.UtcNow;
        var entry = new AuditEntry(now, AuditAction.SessionStarted, peerId, sessionId, SessionAccessLevel.FullControl, "UserAuthorized");

        await log.WriteAsync(entry, ct);
        var entries = await log.ReadAllAsync(ct);

        entries.Count.ShouldBe(1);
        entries[0].PeerId.Value.ShouldBe("739 104 825");
        entries[0].SessionId.ShouldBe(sessionId);
        entries[0].Action.ShouldBe(AuditAction.SessionStarted);
        entries[0].Access.ShouldBe(SessionAccessLevel.FullControl);
        entries[0].Reason.ShouldBe("UserAuthorized");
    }

    [Fact]
    public async Task ReadAllAsync_WhenCorruptLineExists_SkipsWithoutThrowing()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new FileAuditLog(_tempFile);
        var sessionId = SessionId.CreateNew();
        var peerId = new PeerId("123 456 789");
        var validEntry = new AuditEntry(DateTimeOffset.UtcNow, AuditAction.ConsentGranted, peerId, sessionId);

        await log.WriteAsync(validEntry, ct);
        await File.AppendAllTextAsync(_tempFile, "{ broken json line" + Environment.NewLine, ct);
        await log.WriteAsync(validEntry, ct);

        var entries = await log.ReadAllAsync(ct);
        entries.Count.ShouldBe(2);
    }

    [Fact]
    public async Task WriteAsync_ConcurrentWrites_SucceedsWithoutIOException()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new FileAuditLog(_tempFile);
        var peerId = new PeerId("739 104 825");
        var sessionId = SessionId.CreateNew();

        var tasks = Enumerable.Range(0, 30).Select(i =>
        {
            var entry = new AuditEntry(DateTimeOffset.UtcNow, AuditAction.ConsentGranted, peerId, sessionId, null, $"req-{i}");
            return log.WriteAsync(entry, ct);
        });

        await Task.WhenAll(tasks);
        var entries = await log.ReadAllAsync(ct);
        entries.Count.ShouldBe(30);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile))
        {
            File.Delete(_tempFile);
        }
    }
}
