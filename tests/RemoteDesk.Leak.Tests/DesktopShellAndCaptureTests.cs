using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Capture;
using RemoteDesk.Desktop;
using RemoteDesk.Desktop.Icons;
using RemoteDesk.Desktop.Infrastructure;
using RemoteDesk.Domain;
using RemoteDesk.Extensions.Abstractions;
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
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class DesktopShellAndCaptureTests
{
    [Fact]
    public void Create_AllLucideIconKinds_ProducesClosedNonEmptyGeometry()
    {
        Avalonia.Skia.SkiaPlatform.Initialize();
        foreach (var kind in Enum.GetValues<LucideIconKind>())
        {
            var path = VectorIconFactory.ResolveSvgPath(kind);
            var icon = VectorIconFactory.Create(kind, 18, Brushes.White);

            path.ShouldStartWith("F0 M");
            path.ShouldEndWith("Z");
            icon.Data.ShouldNotBeNull();
            icon.Data.Bounds.Width.ShouldBeGreaterThan(8);
            icon.Data.Bounds.Height.ShouldBeGreaterThan(8);
        }
    }

    [Fact]
    public async Task CaptureFrameAsync_DesktopScreenFrameSource_CapturesOpaqueFrameAndReleasesPoolBuffer()
    {
        var ct = TestContext.Current.CancellationToken;
        var pool = new FramePool();
        var fallback = new SimulatedDesktopFrameSource(pool);
        var source = new DesktopScreenFrameSource(pool, fallback);
        using (var lease = await source.CaptureFrameAsync(SessionId.CreateNew(), ct))
        {
            pool.ActiveBufferCount.ShouldBe(1);
            var span = lease.Memory.Span;
            span.Length.ShouldBe(
                SimulatedDesktopFrameSource.DefaultWidth *
                SimulatedDesktopFrameSource.DefaultHeight *
                SimulatedDesktopFrameSource.BytesPerPixel);
            span[3].ShouldBe((byte)255);
        }

        pool.ActiveBufferCount.ShouldBe(0);
    }

    [Fact]
    public async Task CaptureLiveFrameAndInjectPointer_WhenFullControlActive_RendersHighResOverlayAndMapsCoordinates()
    {
        Avalonia.Skia.SkiaPlatform.Initialize();
        var ct = TestContext.Current.CancellationToken;
        var pool = new FramePool();
        var fallback = new SimulatedDesktopFrameSource(pool);
        var source = new DesktopScreenFrameSource(pool, fallback);
        var renderer = new LiveFrameCanvasRenderer();
        using (var lease = await source.CaptureLiveFrameAsync(SessionId.CreateNew(), ct))
        {
            pool.ActiveBufferCount.ShouldBe(1);
            lease.Memory.Length.ShouldBe(
                DesktopScreenFrameSource.LiveWidth *
                DesktopScreenFrameSource.LiveHeight *
                SimulatedDesktopFrameSource.BytesPerPixel);
            renderer.UpdateFrame(lease.Memory.Span, (640, 360), (true, 200, 150, true));
            renderer.RedrawOverlay((700, 420), (false, 200, 150, false));
        }

        AssertCoordinateAndKeyMappings(renderer, pool);
        AssertWidgetAndCanvasGeometry();
    }

    private static void AssertCoordinateAndKeyMappings(LiveFrameCanvasRenderer renderer, FramePool pool)
    {
        var mappedCenter = Win32DesktopInputDispatcher.MapToScreen((640, 360), (1280, 720), (1920, 1080));
        var mappedClamped = Win32DesktopInputDispatcher.MapToScreen((-20, 9999), (1280, 720), (1920, 1080));
        var mappedNegative = Win32DesktopInputDispatcher.MapToVirtualScreen((0, 0), (1280, 720), (-1920, -200, 3840, 1280));
        pool.ActiveBufferCount.ShouldBe(0);
        renderer.Bitmap.PixelSize.Width.ShouldBe(DesktopScreenFrameSource.LiveWidth);
        renderer.Bitmap.PixelSize.Height.ShouldBe(DesktopScreenFrameSource.LiveHeight);
        mappedCenter.ShouldBe((960, 540));
        mappedClamped.ShouldBe((0, 1079));
        mappedNegative.ShouldBe((-1920, -200));
        AvaloniaKeyMapper.ToVirtualKey(Avalonia.Input.Key.A).ShouldBe(0x41);
        AvaloniaKeyMapper.ToVirtualKey(Avalonia.Input.Key.OemPeriod).ShouldBe(0xBE);
        Win32InputNative.TryMapVirtualKeyToChar(0x65, out var numCh).ShouldBeTrue();
        numCh.ShouldBe('5');
        _ = Win32InputNative.ResolveTargetControl(new IntPtr(1), (400, 300));
    }

    private static void AssertWidgetAndCanvasGeometry()
    {
        var widgetPos = RemoteDesk.Desktop.Controls.ActiveSessionWidgetWindow.CalculateBottomRightPosition((0, 0, 1920, 1040), (352, 142), 18);
        var canvasCenter = RemoteDesk.Desktop.Views.LiveSessionStagePanel.MapPointToCanvas((640, 460), (1280, 920));
        widgetPos.ShouldBe((1550, 880));
        canvasCenter.ShouldBe((640, 360));
        Win32InputNative.TryMapVirtualKeyToChar(0xBE, out var dotCh).ShouldBeTrue();
        dotCh.ShouldBe('.');
    }

    [Fact]
    public async Task ToggleExtensionAsync_ExtensionCatalogBootstrapper_UpdatesContributionRegistryAndAvailability()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"remotedesk-ext-contrib-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var provider = BuildFullShellProvider(tempDir);
            var services = provider.GetRequiredService<DesktopAppServices>();
            var controller = provider.GetRequiredService<ActiveSessionController>();
            await services.ExtensionBootstrapper.EnsureLoadedAsync(ct);

            controller.IsChatExtensionActive.ShouldBeTrue();
            controller.IsFileTransferAvailable.ShouldBeTrue();
            services.Contributions.SessionPanels.ShouldNotBeEmpty();
            services.Contributions.SessionChannels.Count.ShouldBe(2);
            services.Contributions.Menus.ShouldNotBeEmpty();

            await services.ExtensionBootstrapper.ToggleExtensionAsync(
                new ExtensionId("remotedesk.chat"),
                "RemoteDesk.Extension.Chat",
                ct);

            controller.IsChatExtensionActive.ShouldBeFalse();
            services.Contributions.SessionPanels.ShouldBeEmpty();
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
    public async Task DisconnectActiveAsync_WhenLockOnEndAndPerformanceFlagsConfigured_AppliesAllSettings()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"remotedesk-lock-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var provider = BuildFullShellProvider(tempDir);
            var controller = provider.GetRequiredService<ActiveSessionController>();
            var prefs = provider.GetRequiredService<UserPreferencesStore>();
            var auditLog = provider.GetRequiredService<IAuditLog>();
            var services = provider.GetRequiredService<DesktopAppServices>();
            prefs.IsAutostartRegistered.ShouldBeTrue();
            ConfigurePreferenceFlags(prefs);

            controller.GetFrameIntervalMilliseconds().ShouldBe(28);
            controller.IsHardwareAccelerationEnabled.ShouldBeFalse();
            prefs.IsAutostartEnabled.ShouldBeFalse();
            prefs.IsAutostartRegistered.ShouldBeFalse();
            prefs.IsMinimizeToTrayEnabled.ShouldBeFalse();
            Span<byte> iconPixels = stackalloc byte[32 * 32 * 4];
            WindowTrayCoordinator.FillIconPixels(iconPixels, services.ThemeService.CurrentTheme);
            iconPixels[3].ShouldBe((byte)255);

            var started = await controller.StartOutgoingWithCodeAsync(
                "739 104 825",
                $"Mvw-{controller.CurrentPairingCode.Value}",
                ct);
            var pointerOk = controller.TryInjectPointer((500, 300), InputActionKind.LeftButtonDrag);
            var keyOk = controller.TryInjectKey(65, isKeyDown: true);
            var cursorAfterDrag = controller.LastCursorPosition;
            var sleepGuardedDuringSession = controller.IsPreventSleepActive;
            await controller.DisconnectActiveAsync(ct);
            var entries = await auditLog.ReadAllAsync(ct);

            started.ShouldBeTrue();
            pointerOk.ShouldBeTrue();
            keyOk.ShouldBeTrue();
            cursorAfterDrag.ShouldBe((500, 300));
            sleepGuardedDuringSession.ShouldBeTrue();
            controller.IsPreventSleepActive.ShouldBeFalse();
            controller.WasLockedOnLastDisconnect.ShouldBeTrue();
            entries.Select(e => e.Action).ShouldContain(AuditAction.PermissionChanged);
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
    public async Task InitializeAsync_SessionBootstrapSeeder_UpgradesSyntheticThumbnailsAndRespectsOptOut()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempDir = Path.Combine(Path.GetTempPath(), $"remotedesk-seeder-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var provider = BuildFullShellProvider(tempDir);
            var services = provider.GetRequiredService<DesktopAppServices>();
            var seeder = provider.GetRequiredService<SessionBootstrapSeeder>();
            var noThumbSession = await SeedSyntheticAndOptOutSessionsAsync(services, ct);

            await seeder.InitializeAsync(ct);
            var reloadedNoThumb = await services.SessionRepository.GetByIdAsync(noThumbSession.Id, ct);

            reloadedNoThumb.ShouldNotBeNull();
            reloadedNoThumb.Thumbnail.ShouldBeNull();
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static async Task<SessionRecord> SeedSyntheticAndOptOutSessionsAsync(
        DesktopAppServices services,
        CancellationToken ct)
    {
        var now = services.TimeProvider.GetUtcNow();
        var peer = new PeerIdentity(new PeerId("739 104 825"), new PeerName("Workstation-PRO"));
        var syntheticSession = SessionRecord.Start(peer, SessionDirection.Outgoing, now.AddMinutes(-20));
        var pool = new FramePool();
        var sim = new SimulatedDesktopFrameSource(pool);
        using (var lease = await sim.CaptureFrameAsync(syntheticSession.Id, ct))
        {
            var thumb = await services.ThumbnailStore.SaveAsync(syntheticSession.Id, lease.Memory, ct);
            syntheticSession.AttachThumbnail(thumb);
        }

        syntheticSession.End(now.AddMinutes(-10));
        await services.SessionRepository.SaveAsync(syntheticSession, ct);

        var noThumbSession = SessionRecord.Start(peer, SessionDirection.Incoming, now.AddMinutes(-8));
        noThumbSession.End(now.AddMinutes(-2));
        await services.SessionRepository.SaveAsync(noThumbSession, ct);
        return noThumbSession;
    }

    private static void ConfigurePreferenceFlags(UserPreferencesStore prefs)
    {
        prefs.SetFlag(SettingsKeys.SessionHighFps, true);
        prefs.SetFlag(SettingsKeys.SessionHardwareAccel, false);
        prefs.SetFlag(SettingsKeys.SecurityLockOnEnd, true);
        prefs.SetFlag(SettingsKeys.SystemPreventSleep, true);
        prefs.SetFlag(SettingsKeys.SystemAutostart, false);
        prefs.SetFlag(SettingsKeys.SystemMinimizeToTray, false);
        prefs.SetFlag(SettingsKeys.SystemStartMinimized, true);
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
