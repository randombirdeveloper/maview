using NSubstitute;
using RemoteDesk.Application;
using RemoteDesk.Security;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Consent;
using RemoteDesk.Security.Indicator;
using RemoteDesk.Security.Pairing;
using Shouldly;
using Xunit;

namespace RemoteDesk.Domain.Tests;

public sealed class SecurityAndSessionWorkflowTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"remotedesk-security-{Guid.NewGuid():N}");

    public SecurityAndSessionWorkflowTests() => Directory.CreateDirectory(_tempRoot);

    [Fact]
    public async Task HandleAsync_ConsentGranted_StartsSessionActivatesIndicatorAndAudits()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero);
        var (handler, gate, indicator, auditLog) = CreateWorkflowStack(isGranted: true, now);
        var peer = new PeerIdentity(new PeerId("123456789"), new PeerName("Support-Tech"));
        var request = new StartSessionRequest(peer, SessionDirection.Incoming, SessionAccessLevel.FullControl);

        var session = await handler.HandleAsync(request, ct);
        var entries = await auditLog.ReadAllAsync(ct);

        session.IsActive.ShouldBeTrue();
        gate.IsGranted(session.Id).ShouldBeTrue();
        indicator.IsVisible.ShouldBeTrue();
        indicator.ActivePeerName.ShouldBe(peer.Name);
        entries.Select(item => item.Action).ShouldContain(AuditAction.SessionStarted);
    }

    [Fact]
    public async Task HandleAsync_ConsentDenied_ThrowsConsentDeniedExceptionAndLogsDenial()
    {
        var ct = TestContext.Current.CancellationToken;
        var now = new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero);
        var (handler, _, indicator, auditLog) = CreateWorkflowStack(isGranted: false, now);
        var peer = new PeerIdentity(new PeerId("123456789"), new PeerName("Support-Tech"));
        var request = new StartSessionRequest(peer, SessionDirection.Incoming, SessionAccessLevel.FullControl);

        await Should.ThrowAsync<ConsentDeniedException>(() => handler.HandleAsync(request, ct));
        var entries = await auditLog.ReadAllAsync(ct);

        indicator.IsVisible.ShouldBeFalse();
        entries.Select(item => item.Action).ShouldContain(AuditAction.ConsentDenied);
    }

    [Fact]
    public void Revoke_ActiveSession_RemovesGrantImmediately()
    {
        var now = new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero);
        var (_, gate, indicator, _) = CreateWorkflowStack(isGranted: true, now);
        var sessionId = SessionId.CreateNew();
        gate.RegisterSession(sessionId, SessionAccessLevel.FullControl);
        indicator.Activate(sessionId, new PeerName("Remote-Admin"));

        gate.Revoke(sessionId);
        indicator.Deactivate(sessionId);

        gate.IsGranted(sessionId).ShouldBeFalse();
        gate.GetGrantedAccess(sessionId).ShouldBe(SessionAccessLevel.None);
        indicator.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void TryRedeem_SingleUseAndExpiringPairingCode_EnforcesSingleUseAndExpiry()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero));
        var generator = new PairingCodeGenerator(clock);
        var validator = new PairingCodeValidator(clock, maxFailedAttempts: 2);
        var code = generator.Generate(TimeSpan.FromMinutes(5));
        validator.Issue(code);

        var firstRedeem = validator.TryRedeem(code.Value);
        var secondRedeem = validator.TryRedeem(code.Value);

        firstRedeem.ShouldBeTrue();
        secondRedeem.ShouldBeFalse();
    }

    [Fact]
    public void TryRedeem_ExpiredOrRepeatedFailures_RejectsAndLocksOut()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero));
        var generator = new PairingCodeGenerator(clock);
        var validator = new PairingCodeValidator(clock, maxFailedAttempts: 2);
        var code = generator.Generate(TimeSpan.FromMinutes(1));
        validator.Issue(code);
        clock.CurrentUtcNow = clock.CurrentUtcNow.AddMinutes(2);

        validator.TryRedeem(code.Value).ShouldBeFalse();
        validator.TryRedeem("000000").ShouldBeFalse();
        validator.IsLockedOut.ShouldBeTrue();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private (StartSessionHandler Handler, InteractiveConsentGate Gate, SessionIndicatorService Indicator, FileAuditLog AuditLog) CreateWorkflowStack(
        bool isGranted,
        DateTimeOffset now)
    {
        var clock = new FixedTimeProvider(now);
        var policy = new UnattendedAccessPolicy();
        var gate = new InteractiveConsentGate(
            (prompt, _) => Task.FromResult(new ConsentDecision(isGranted, prompt.RequestedAccess, now)),
            policy,
            clock);
        var indicator = new SessionIndicatorService();
        var repository = Substitute.For<ISessionRepository>();
        var auditLog = new FileAuditLog(Path.Combine(_tempRoot, "audit.jsonl"));
        var handler = new StartSessionHandler(gate, indicator, repository, auditLog, clock);
        return (handler, gate, indicator, auditLog);
    }
}
