using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using RemoteDesk.Capture;
using RemoteDesk.Desktop;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Desktop.ViewModels;
using RemoteDesk.Domain;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Infrastructure;
using RemoteDesk.Input;
using RemoteDesk.Localization;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Security;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Consent;
using RemoteDesk.Sessions;
using RemoteDesk.Sessions.Abstractions;
using RemoteDesk.Theming;
using RemoteDesk.Theming.Abstractions;
using RemoteDesk.Transport;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class FramePoolAndViewModelLeakTests
{
    [Fact]
    public void RentAndShare_WhenAllLeasesDisposed_ReturnsBufferToPool()
    {
        var pool = new FramePool();
        using (var shared = RentAndSharePrimary(pool))
        {
            pool.ActiveBufferCount.ShouldBe(1);
        }

        pool.ActiveBufferCount.ShouldBe(0);
    }

    private static FrameLease RentAndSharePrimary(FramePool pool)
    {
        using var primary = pool.Rent(1024);
        pool.ActiveBufferCount.ShouldBe(1);
        return primary.Share();
    }

    [Fact]
    public async Task CaptureFrameAsync_SimulatedDesktopFrameSource_RentsAndReturnsBufferWithoutLeak()
    {
        var ct = TestContext.Current.CancellationToken;
        var pool = new FramePool();
        var source = new SimulatedDesktopFrameSource(pool);
        var sessionId = SessionId.CreateNew();
        using (var lease = await source.CaptureFrameAsync(sessionId, ct))
        {
            pool.ActiveBufferCount.ShouldBe(1);
            var expectedBytes = SimulatedDesktopFrameSource.DefaultWidth * SimulatedDesktopFrameSource.DefaultHeight * SimulatedDesktopFrameSource.BytesPerPixel;
            lease.Memory.Length.ShouldBe(expectedBytes);
        }

        pool.ActiveBufferCount.ShouldBe(0);
    }

    [Fact]
    public void SetFlagAndApprovePeer_UserPreferencesStore_PersistsToDiskAndSyncsUnattendedPolicy()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"remotedesk-prefs-{Guid.NewGuid():N}.json");
        try
        {
            var policy = new UnattendedAccessPolicy();
            var store = new UserPreferencesStore(tempPath, policy);
            store.SetFlag(CommonKeys.OptionUnattended, true);
            store.ApprovePeer("739 104 825");

            var reloadedPolicy = new UnattendedAccessPolicy();
            var reloadedStore = new UserPreferencesStore(tempPath, reloadedPolicy);

            reloadedStore.GetFlag(CommonKeys.OptionUnattended, false).ShouldBeTrue();
            reloadedPolicy.CanAutoApprove(new PeerId("739 104 825")).ShouldBeTrue();
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public void TryInject_WhenConsentRevoked_StopsInputImmediately()
    {
        var gate = Substitute.For<IConsentGate>();
        var sessionId = SessionId.CreateNew();
        gate.GetGrantedAccess(sessionId).Returns(SessionAccessLevel.FullControl);
        var injector = new GuardedInputInjector(gate);
        var evt = new InputEvent(100, 200, 13);

        injector.TryInject(sessionId, evt).ShouldBeTrue();
        gate.GetGrantedAccess(sessionId).Returns(SessionAccessLevel.None);

        injector.TryInject(sessionId, evt).ShouldBeFalse();
    }

    [Fact]
    public void Dispose_SettingsViewModel_ReleasesLocalizationAndThemeSubscriptions()
    {
        using var provider = BuildDesktopServiceProvider();
        var localization = provider.GetRequiredService<ILocalizationService>();
        var themeService = provider.GetRequiredService<IThemeService>();
        var changedCount = 0;
        var viewModel = provider.GetRequiredService<SettingsViewModel>();
        viewModel.PropertyChanged += (_, _) => changedCount++;

        viewModel.SelectLanguage("tr");
        viewModel.SelectTheme(SchemeId.Light, PaletteId.Blue);
        changedCount.ShouldBe(2);

        viewModel.Dispose();
        localization.SwitchLanguage("en");
        themeService.Apply(SchemeId.DarkGray, PaletteId.Red);

        changedCount.ShouldBe(2);
    }

    [Fact]
    public async Task RefreshAsync_SessionListViewModel_MapsAndFindsByIdWithoutIndexCoupling()
    {
        var ct = TestContext.Current.CancellationToken;
        using var provider = BuildDesktopServiceProvider();
        var catalog = provider.GetRequiredService<ISessionCatalog>();
        var session = SessionRecord.Start(
            new PeerIdentity(new PeerId("123456789"), new PeerName("Design-Host")),
            SessionDirection.Outgoing,
            new DateTimeOffset(2026, 4, 20, 12, 0, 0, TimeSpan.Zero));
        session.End(session.StartedAt.AddMinutes(10));
        catalog.ListAsync(ct).Returns([session]);
        using var viewModel = provider.GetRequiredService<SessionListViewModel>();

        await viewModel.RefreshAsync(ct);
        var found = viewModel.FindById(session.Id);

        found.ShouldNotBeNull();
        found.PeerDisplayName.ShouldBe("Design-Host");
    }

    [Fact]
    public async Task SendAndReceiveAsync_LoopbackSecureChannel_RoundTripsPayloadAndDisposes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var channel = new LoopbackSecureChannel();
        var expected = new byte[] { 10, 20, 30, 40 };

        await channel.SendAsync(expected, ct);
        var received = await channel.ReceiveAsync(ct);

        received.ToArray().ShouldBe(expected);
    }

    [Fact]
    public void RevokePeerAndLinkedFlags_UserPreferencesStore_RemovesPeerAndSyncsThumbnailFlags()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"remotedesk-prefs-{Guid.NewGuid():N}.json");
        try
        {
            var policy = new UnattendedAccessPolicy();
            var store = new UserPreferencesStore(tempPath, policy);
            store.SetFlag(CommonKeys.OptionUnattended, true);
            store.ApprovePeer("739 104 825");
            store.RevokePeer("739 104 825");
            store.SetFlag(CommonKeys.OptionCaptureThumbnail, false);

            var reloadedPolicy = new UnattendedAccessPolicy();
            var reloadedStore = new UserPreferencesStore(tempPath, reloadedPolicy);

            reloadedPolicy.CanAutoApprove(new PeerId("739 104 825")).ShouldBeFalse();
            reloadedStore.GetFlag(SettingsKeys.ThumbnailsEnabled, true).ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public async Task StartOutgoingWithCodeAsync_WhenSessionAlreadyActive_SwitchesPeerAndExchangesEncryptedMessage()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"remotedesk-shell-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var provider = BuildFullShellProvider(tempDir);
            var controller = provider.GetRequiredService<ActiveSessionController>();
            var firstCode = $"Mvw-{controller.CurrentPairingCode.Value}";
            var firstStarted = await controller.StartOutgoingWithCodeAsync("739 104 825", firstCode, ct);
            var secondCode = $"Mvw-{controller.CurrentPairingCode.Value}";
            var secondStarted = await controller.StartOutgoingWithCodeAsync("518 209 441", secondCode, ct);
            var activePeerName = controller.ActiveSession?.Peer.Name.Value;
            var echoed = await controller.ExchangeChannelMessageAsync("ping-test", ct);
            var injected = controller.TryInjectInput(120, 90, 1);
            await controller.DisconnectActiveAsync(ct);

            firstStarted.ShouldBeTrue();
            secondStarted.ShouldBeTrue();
            activePeerName.ShouldBe("Design-Studio-X1");
            echoed.ShouldBe("ping-test");
            injected.ShouldBeTrue();
            controller.GetTelemetrySnapshot().RouteMode.ShouldBe(TransportRouteMode.DirectPeerTls);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SyncClipboardAndToggleFullControl_ActiveSessionController_AuditsClipboardAndSyncsAccessGrant()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"remotedesk-clip-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var provider = BuildFullShellProvider(tempDir);
            var controller = provider.GetRequiredService<ActiveSessionController>();
            var prefs = provider.GetRequiredService<UserPreferencesStore>();
            var auditLog = provider.GetRequiredService<IAuditLog>();
            await controller.StartOutgoingWithCodeAsync("739 104 825", $"Mvw-{controller.CurrentPairingCode.Value}", ct);
            var synced = await controller.SyncClipboardAsync("clip-token", ct);
            prefs.SetFlag(CommonKeys.OptionFullControl, false);
            var blocked = controller.TryInjectInput(50, 50, 1);
            var entries = await auditLog.ReadAllAsync(ct);
            await controller.DisconnectActiveAsync(ct);

            synced.ShouldBe("CLIP:clip-token");
            blocked.ShouldBeFalse();
            entries.Select(e => e.Action).ShouldContain(AuditAction.ClipboardSynchronized);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static ServiceProvider BuildFullShellProvider(string tempDir)
    {
        var services = new ServiceCollection();
        var repoRoot = FindRepoRoot();
        var consentBridge = new ConsentModalBridge();
        services.AddSingleton(TimeProvider.System);
        services.AddRemoteDeskLocalization(Path.Combine(repoRoot, "locales"));
        services.AddRemoteDeskTheming(Path.Combine(tempDir, "theme.json"));
        services.AddRemoteDeskInfrastructure($"Data Source={Path.Combine(tempDir, "sessions.db")};Pooling=False");
        services.AddRemoteDeskSessions(tempDir);
        services.AddRemoteDeskSecurity(Path.Combine(tempDir, "audit.jsonl"), consentBridge.PromptAsync);
        services.AddRemoteDeskCapture();
        services.AddRemoteDeskInput();
        services.AddRemoteDeskTransport();
        services.AddRemoteDeskExtensionHost();
        services.AddRemoteDeskDesktopShell(Path.Combine(tempDir, "prefs.json"), consentBridge);
        return services.BuildServiceProvider();
    }

    private static ServiceProvider BuildDesktopServiceProvider()
    {
        var services = new ServiceCollection();
        var repoRoot = FindRepoRoot();
        var tempSettings = Path.Combine(Path.GetTempPath(), $"remotedesk-theme-{Guid.NewGuid():N}.json");
        services.AddRemoteDeskLocalization(Path.Combine(repoRoot, "locales"));
        services.AddRemoteDeskTheming(tempSettings);
        services.AddSingleton(_ => Substitute.For<ISessionCatalog>());
        services.AddRemoteDeskDesktop();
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
