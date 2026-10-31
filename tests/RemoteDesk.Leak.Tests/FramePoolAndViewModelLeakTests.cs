using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using RemoteDesk.Capture;
using RemoteDesk.Desktop;
using RemoteDesk.Desktop.ViewModels;
using RemoteDesk.Domain;
using RemoteDesk.Input;
using RemoteDesk.Localization;
using RemoteDesk.Localization.Abstractions;
using RemoteDesk.Security.Consent;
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
