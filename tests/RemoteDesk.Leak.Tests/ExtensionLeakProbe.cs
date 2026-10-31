using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Extensions.Host;
using RemoteDesk.Localization;

namespace RemoteDesk.Leak.Tests;

internal static class ExtensionLeakProbe
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static async Task<WeakReference> LoadAndUnloadAsync(string extensionDirectory)
    {
        var services = new ServiceCollection();
        services.AddRemoteDeskLocalization(FindLocalesRoot());
        services.AddRemoteDeskExtensionHost();
        await using var provider = services.BuildServiceProvider();
        var host = provider.GetRequiredService<IExtensionHost>();
        var id = await host.LoadFromDirectoryAsync(extensionDirectory, CancellationToken.None);
        return await host.UnloadAsync(id, CancellationToken.None);
    }

    public static void ForceCollection(WeakReference weakReference)
    {
        for (var i = 0; i < 10 && weakReference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    public static string FindChatExtensionDirectory() =>
        Path.Combine(FindRepositoryRoot(), "extensions", "RemoteDesk.Extension.Chat", "bin", "Debug", "net10.0");

    private static string FindLocalesRoot() =>
        Path.Combine(FindRepositoryRoot(), "locales");

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        return current?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
