using System.Text;
using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Capture;
using RemoteDesk.Desktop;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Infrastructure;
using RemoteDesk.Input;
using RemoteDesk.Localization;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security;
using RemoteDesk.Security.Audit;
using RemoteDesk.Sessions;
using RemoteDesk.Theming;
using RemoteDesk.Transport;
using RemoteDesk.Transport.Codecs;
using RemoteDesk.Transport.Streams;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class TransportChannelLeakTests
{
    [Fact]
    public async Task DialAndAcceptEncryptedAsync_TcpPeerTransportNode_EstablishesEcdhAesGcmSessionAndRoundTripsFramedPackets()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var hostNode = new TcpPeerTransportNode();
        await using var viewerChannel = await hostNode.DialEncryptedAsync(ct);
        await using var hostChannel = await hostNode.AcceptEncryptedAsync(ct);

        var outgoingPacket = new TransportPacket(
            TransportPacketKind.ChatMessage,
            SequenceNumber: 7,
            Encoding.UTF8.GetBytes("Encrypted-Hello-P2P"));
        var encoded = PacketFrameCodec.Encode(outgoingPacket);

        await viewerChannel.SendAsync(encoded, ct);
        var receivedBytes = await hostChannel.ReceiveAsync(ct);
        var decoded = PacketFrameCodec.Decode(receivedBytes);

        decoded.Kind.ShouldBe(TransportPacketKind.ChatMessage);
        decoded.SequenceNumber.ShouldBe(7);
        Encoding.UTF8.GetString(decoded.Payload.Span).ShouldBe("Encrypted-Hello-P2P");
    }

    [Fact]
    public async Task RegisterAndResolvePeerAsync_SignalingClient_ResolvesEndpointAndRoutesSignals()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var signaling = new SignalingClient();
        var hostId = new PeerId("482 910 337");
        var viewerId = new PeerId("739 104 825");

        await signaling.RegisterPeerAsync(hostId, "127.0.0.1:49210", ct);
        var resolved = await signaling.ResolvePeerEndpointAsync(hostId, ct);
        await signaling.SendSignalAsync(new SignalingMessage("OFFER", viewerId, hostId) { Payload = "ECDH-KEY" }, ct);
        var received = await signaling.ReceiveSignalAsync(ct);

        resolved.ShouldBe("127.0.0.1:49210");
        received.Kind.ShouldBe("OFFER");
        received.SourcePeer.ShouldBe(viewerId);
        received.Payload.ShouldBe("ECDH-KEY");
    }

    [Fact]
    public async Task StartOutgoingWithCodeAsync_ActiveSessionController_EnforcesPairingPolicyTracksTelemetryAndAuditsActions()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"maview-e2e-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await VerifyControllerWorkflowAsync(tempDir, ct);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static async Task VerifyControllerWorkflowAsync(string tempDir, CancellationToken ct)
    {
        await using var provider = BuildFullShellProvider(tempDir);
        var controller = provider.GetRequiredService<ActiveSessionController>();
        var services = provider.GetRequiredService<DesktopAppServices>();
        (await controller.StartOutgoingWithCodeAsync("739 104 825", "Mvw-000000", ct)).ShouldBeFalse();
        controller.LastErrorKey.ShouldBe(ErrorKeys.InvalidPairingCode);
        var validCode = $"Mvw-{controller.CurrentPairingCode.Value}";
        (await controller.StartOutgoingWithCodeAsync("739 104 825", validCode, ct)).ShouldBeTrue();
        await controller.ToggleActiveAccessLevelAsync(ct);
        (await controller.ExchangeChannelMessageAsync("FILE:diag.tar.zst:1024", ct)).ShouldBe("FILE:diag.tar.zst:1024");
        await controller.DisconnectActiveAsync(ct);
        var actions = (await services.AuditLog.ReadAllAsync(ct)).Select(e => e.Action).ToList();
        actions.ShouldContain(AuditAction.PairingCodeFailed);
        actions.ShouldContain(AuditAction.PermissionChanged);
        actions.ShouldContain(AuditAction.FileTransferred);
    }

    private static ServiceProvider BuildFullShellProvider(string appData)
    {
        var services = new ServiceCollection();
        var repoRoot = FindRepoRoot();
        var consentBridge = new ConsentModalBridge();
        services.AddSingleton(TimeProvider.System);
        services.AddRemoteDeskLocalization(Path.Combine(repoRoot, "locales"));
        services.AddRemoteDeskTheming(Path.Combine(appData, "theme.json"));
        services.AddRemoteDeskInfrastructure($"Data Source={Path.Combine(appData, "sessions.db")};Pooling=False");
        services.AddRemoteDeskSessions(appData);
        services.AddRemoteDeskSecurity(Path.Combine(appData, "audit.jsonl"), consentBridge.PromptAsync);
        services.AddRemoteDeskCapture();
        services.AddRemoteDeskInput();
        services.AddRemoteDeskTransport();
        services.AddRemoteDeskExtensionHost();
        services.AddRemoteDeskDesktopShell(Path.Combine(appData, "prefs.json"), consentBridge);
        return services.BuildServiceProvider();
    }

    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        return current!.FullName;
    }
}
