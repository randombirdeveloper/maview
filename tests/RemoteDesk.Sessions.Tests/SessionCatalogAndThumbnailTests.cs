using NSubstitute;
using RemoteDesk.Domain;
using RemoteDesk.Infrastructure;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Sessions.Catalog;
using RemoteDesk.Sessions.Retention;
using RemoteDesk.Sessions.Thumbnails;
using Shouldly;
using Xunit;

namespace RemoteDesk.Sessions.Tests;

public sealed class SessionCatalogAndThumbnailTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"remotedesk-sessions-{Guid.NewGuid():N}");

    public SessionCatalogAndThumbnailTests() => Directory.CreateDirectory(_tempRoot);

    [Fact]
    public void ResolveImagePath_SessionId_IncludesFullGuidAndNeverCollides()
    {
        var resolver = new ThumbnailPathResolver(_tempRoot);
        var idA = SessionId.CreateNew();
        var idB = SessionId.CreateNew();

        var pathA = resolver.ResolveImagePath(idA);
        var pathB = resolver.ResolveImagePath(idB);

        pathA.Value.ShouldContain(idA.ToString());
        pathA.ShouldNotBe(pathB);
    }

    [Fact]
    public async Task SaveAndReadVerifiedAsync_TwoSessionsAtSameInstant_KeepSeparateThumbnails()
    {
        var ct = TestContext.Current.CancellationToken;
        var store = new ThumbnailStore(new ThumbnailPathResolver(_tempRoot));
        var idA = SessionId.CreateNew();
        var idB = SessionId.CreateNew();

        await store.SaveAsync(idA, new byte[] { 1, 2, 3, 4 }, ct);
        await store.SaveAsync(idB, new byte[] { 9, 8, 7, 6 }, ct);
        var readA = await store.ReadVerifiedAsync(idA, ct);
        var readB = await store.ReadVerifiedAsync(idB, ct);

        readA.IsPlaceholder.ShouldBeFalse();
        readB.IsPlaceholder.ShouldBeFalse();
        readA.Payload.ToArray().ShouldNotBe(readB.Payload.ToArray());
    }

    [Fact]
    public async Task ReadVerifiedAsync_CorruptedFileOnDisk_ReturnsPlaceholderWithoutThrowing()
    {
        var ct = TestContext.Current.CancellationToken;
        var resolver = new ThumbnailPathResolver(_tempRoot);
        var store = new ThumbnailStore(resolver);
        var id = SessionId.CreateNew();
        await store.SaveAsync(id, new byte[] { 10, 20, 30 }, ct);
        await File.WriteAllBytesAsync(resolver.ResolveImagePath(id).Value, [99, 99, 99], ct);

        var read = await store.ReadVerifiedAsync(id, ct);

        read.IsPlaceholder.ShouldBeTrue();
        read.Payload.Length.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task ListAndDeleteAsync_CatalogAndSqliteRepository_OrdersNewestFirstAndDeletesThumbnail()
    {
        var ct = TestContext.Current.CancellationToken;
        var (repository, resolver, store, catalog) = CreateCatalogStack();
        var older = await SaveSampleSessionAsync(repository, store, new DateTimeOffset(2026, 4, 20, 10, 0, 0, TimeSpan.Zero));
        var newer = await SaveSampleSessionAsync(repository, store, new DateTimeOffset(2026, 4, 20, 11, 0, 0, TimeSpan.Zero));

        var list = await catalog.ListAsync(ct);
        await catalog.DeleteAsync(older.Id, ct);
        var afterDelete = await catalog.ListAsync(ct);

        list.Select(item => item.Id).ShouldBe([newer.Id, older.Id]);
        afterDelete.Select(item => item.Id).ShouldBe([newer.Id]);
        File.Exists(resolver.ResolveImagePath(older.Id).Value).ShouldBeFalse();
    }

    [Fact]
    public async Task SweepExpiredAsync_RetentionPolicy_RemovesExpiredSessionsAndThumbnails()
    {
        var ct = TestContext.Current.CancellationToken;
        var (repository, _, store, catalog) = CreateCatalogStack();
        var now = new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero);
        var expired = await SaveSampleSessionAsync(repository, store, now.AddDays(-10));
        var recent = await SaveSampleSessionAsync(repository, store, now.AddHours(-1));
        var sweeper = new RetentionSweeper(repository, catalog, new ManualTimeProvider(now));

        var deleted = await sweeper.SweepExpiredAsync(new RetentionPolicy(TimeSpan.FromDays(7)), ct);
        var remaining = await catalog.ListAsync(ct);

        deleted.ShouldBe(1);
        remaining.Select(item => item.Id).ShouldBe([recent.Id]);
        remaining.Select(item => item.Id).ShouldNotContain(expired.Id);
    }

    [Fact]
    public void Format_WithActiveLocale_ProducesLocalizedPeerTitle()
    {
        var localizer = Substitute.For<ILocalizer>();
        localizer.Format(SessionKeys.OutgoingTitle, Arg.Any<IReadOnlyDictionary<string, object?>>())
            .Returns("Outgoing to Workstation-A");
        var formatter = new SessionTitleFormatter(localizer);
        var session = SessionRecord.Start(
            new PeerIdentity(new PeerId("123456789"), new PeerName("Workstation-A")),
            SessionDirection.Outgoing,
            new DateTimeOffset(2026, 4, 20, 14, 30, 0, TimeSpan.Zero));

        var title = formatter.Format(session);

        title.ShouldContain("Workstation-A");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private (SqliteSessionRepository Repository, ThumbnailPathResolver Resolver, ThumbnailStore Store, SessionCatalog Catalog) CreateCatalogStack()
    {
        var dbPath = Path.Combine(_tempRoot, "sessions.db");
        var repository = new SqliteSessionRepository($"Data Source={dbPath};Pooling=False");
        var resolver = new ThumbnailPathResolver(_tempRoot);
        var store = new ThumbnailStore(resolver);
        var catalog = new SessionCatalog(repository, store);
        return (repository, resolver, store, catalog);
    }

    private static async Task<SessionRecord> SaveSampleSessionAsync(
        SqliteSessionRepository repository,
        ThumbnailStore store,
        DateTimeOffset startedAtUtc)
    {
        var ct = TestContext.Current.CancellationToken;
        var session = SessionRecord.Start(
            new PeerIdentity(new PeerId("123456789"), new PeerName("Office-PC")),
            SessionDirection.Outgoing,
            startedAtUtc);
        var thumbnail = await store.SaveAsync(session.Id, new byte[] { 1, 2, 3 }, ct);
        session.AttachThumbnail(thumbnail);
        session.End(startedAtUtc.AddMinutes(5));
        await repository.SaveAsync(session, ct);
        return session;
    }
}
