using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class ExtensionUnloadLeakTests
{
    [Fact]
    public async Task UnloadAsync_AfterLoad_AllowsAssemblyLoadContextToBeCollected()
    {
        var directory = ExtensionLeakProbe.FindChatExtensionDirectory();

        var weakReference = await ExtensionLeakProbe.LoadAndUnloadAsync(directory);
        ExtensionLeakProbe.ForceCollection(weakReference);

        weakReference.IsAlive.ShouldBeFalse();
    }
}
