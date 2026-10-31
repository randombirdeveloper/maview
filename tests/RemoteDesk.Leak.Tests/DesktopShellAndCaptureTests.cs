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
            ConfigurePreferenceFlags(prefs);

            controller.GetFrameIntervalMilliseconds().ShouldBe(28);
            controller.IsHardwareAccelerationEnabled.ShouldBeFalse();
            prefs.IsAutostartEnabled.ShouldBeFalse();
            prefs.IsMinimizeToTrayEnabled.ShouldBeFalse();
            prefs.IsStartMinimizedEnabled.ShouldBeTrue();

            var started = await controller.StartOutgoingWithCodeAsync(
                "739 104 825",
                $"Mvw-{controller.CurrentPairingCode.Value}",
                ct);
            var sleepGuardedDuringSession = controller.IsPreventSleepActive;
            await controller.DisconnectActiveAsync(ct);
            var entries = await auditLog.ReadAllAsync(ct);

            started.ShouldBeTrue();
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
