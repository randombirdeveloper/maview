using RemoteDesk.Application;
using RemoteDesk.Security.Consent;
using RemoteDesk.Security.Indicator;
using RemoteDesk.Security.Pairing;
using Shouldly;
using Xunit;

namespace RemoteDesk.Domain.Tests;

public sealed class SecurityHardeningTests
{
    [Fact]
    public void Secrets_WhenFormatted_AreRedactedInToString()
    {
        var code = new PairingCode("123456", DateTimeOffset.UtcNow.AddMinutes(5));
        var peer = new PeerIdentity(new PeerId("739 104 825"), new PeerName("Host"));
        var request = new StartSessionRequest(peer, SessionDirection.Incoming, SessionAccessLevel.FullControl)
        {
            PairingCode = "123456"
        };

        code.ToString().ShouldNotContain("123456");
        code.ToString().ShouldContain("[REDACTED]");
        request.ToString().ShouldNotContain("123456");
        request.ToString().ShouldContain("[REDACTED]");
    }

    [Fact]
    public async Task InteractiveConsentGate_WhenViewOnlyRequested_DoesNotEscalateToFullControl()
    {
        var ct = TestContext.Current.CancellationToken;
        var clock = new FixedTimeProvider(DateTimeOffset.UtcNow);
        var policy = new UnattendedAccessPolicy();
        policy.Enable(SessionAccessLevel.FullControl);
        var peerId = new PeerId("739 104 825");
        policy.ApprovePeer(peerId);

        var gate = new InteractiveConsentGate(
            (p, _) => Task.FromResult(new ConsentDecision(true, SessionAccessLevel.FullControl, DateTimeOffset.UtcNow)),
            policy,
            clock);

        var prompt = new ConsentPrompt(new PeerIdentity(peerId, new PeerName("Viewer")), SessionAccessLevel.ViewOnly, DateTimeOffset.UtcNow);
        var decision = await gate.RequestConsentAsync(prompt, ct);

        decision.IsGranted.ShouldBeTrue();
        decision.GrantedAccess.ShouldBe(SessionAccessLevel.ViewOnly);
    }

    [Fact]
    public void SessionIndicatorService_WhenMultipleSessions_DeactivatingOneLeavesOtherVisible()
    {
        var indicator = new SessionIndicatorService();
        var session1 = SessionId.CreateNew();
        var session2 = SessionId.CreateNew();
        var peer1 = new PeerName("Peer-1");
        var peer2 = new PeerName("Peer-2");

        indicator.Activate(session1, peer1);
        indicator.Activate(session2, peer2);
        indicator.IsVisible.ShouldBeTrue();

        indicator.Deactivate(session1);
        indicator.IsVisible.ShouldBeTrue();
        indicator.ActiveSessionId.ShouldBe(session2);

        indicator.Deactivate(session2);
        indicator.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void PeerId_NormalizesWhitespaceAndDigits()
    {
        var id1 = new PeerId("739 104 825");
        var id2 = new PeerId("739104825");
        var id3 = new PeerId("  739 104 825  ");

        id1.Value.ShouldBe("739 104 825");
        id2.Value.ShouldBe("739 104 825");
        id3.Value.ShouldBe("739 104 825");
        id1.ShouldBe(id2);
        id1.ShouldBe(id3);
    }
}
