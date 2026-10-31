using NSubstitute;
using RemoteDesk.Extensions.Abstractions;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Extensions.Host.Discovery;
using RemoteDesk.Extensions.Host.Lifecycle;
using RemoteDesk.Extensions.Host.Permissions;
using RemoteDesk.Extensions.Host.Registry;
using RemoteDesk.Localization.Abstractions;
using Shouldly;
using Xunit;

namespace RemoteDesk.Extensions.Tests;

public sealed class ExtensionContractTests
{
    [Theory]
    [InlineData("RemoteDesk.Extension.Chat")]
    [InlineData("RemoteDesk.Extension.FileTransfer")]
    public async Task LoadUnloadReload_ForFirstPartyExtension_ManagesStateAndContributions(string projectFolder)
    {
        await using var host = CreateHost();
        var directory = FindExtensionOutputDirectory(projectFolder);

        var id = await host.LoadFromDirectoryAsync(directory, CancellationToken.None);
        host.GetState(id).ShouldBe(ExtensionState.Active);

        await host.UnloadAsync(id, CancellationToken.None);
        host.GetState(id).ShouldBe(ExtensionState.Disabled);
        host.Contributions.SessionChannels.ShouldBeEmpty();

        await host.LoadFromDirectoryAsync(directory, CancellationToken.None);
        host.GetState(id).ShouldBe(ExtensionState.Active);
    }

    [Fact]
    public async Task RequirePermission_WhenPermissionNotDeclared_ThrowsPermissionDeniedException()
    {
        await using var host = CreateHost();
        var manifest = new ExtensionManifest(
            new ExtensionId("remotedesk.restricted"),
            "1.0.0",
            "1.0.0",
            "dummy.dll",
            "DummyType",
            [],
            []);
        var discovered = new DiscoveredExtension(manifest, ".", "dummy.dll");

        await Should.ThrowAsync<PermissionDeniedException>(async () =>
            await host.LoadIsolatedAsync(
                discovered,
                (ctx, _) =>
                {
                    ctx.RequirePermission(ExtensionPermission.Clipboard);
                    return ValueTask.CompletedTask;
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task LoadIsolatedAsync_WhenExtensionThrowsUnhandledException_MarksExtensionFaultedWithoutCrashingHost()
    {
        await using var host = CreateHost();
        var id = new ExtensionId("remotedesk.faulty");
        var manifest = new ExtensionManifest(id, "1.0.0", "1.0.0", "dummy.dll", "DummyType", [], []);
        var discovered = new DiscoveredExtension(manifest, ".", "dummy.dll");

        var loaded = await host.LoadIsolatedAsync(
            discovered,
            (_, _) => throw new InvalidOperationException("Simulated extension failure."),
            CancellationToken.None);

        loaded.ShouldBeFalse();
        host.GetState(id).ShouldBe(ExtensionState.Faulted);
    }

    private static ExtensionHost CreateHost()
    {
        var localeCatalog = Substitute.For<ILocaleCatalog>();
        var registry = new ContributionRegistry(localeCatalog);
        return new ExtensionHost(registry);
    }

    private static string FindExtensionOutputDirectory(string projectFolder)
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        var root = current?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        return Path.Combine(root, "extensions", projectFolder, "bin", "Debug", "net10.0");
    }
}
