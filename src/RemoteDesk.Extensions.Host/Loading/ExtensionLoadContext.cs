using System.Reflection;
using System.Runtime.Loader;
using RemoteDesk.Extensions.Abstractions;

namespace RemoteDesk.Extensions.Host.Loading;

internal sealed class ExtensionLoadContext(string assemblyPath)
    : AssemblyLoadContext($"ext-{Path.GetFileNameWithoutExtension(assemblyPath)}", isCollectible: true)
{
    private static readonly string AbstractionsAssemblyName =
        typeof(IExtension).Assembly.GetName().Name ?? "RemoteDesk.Extensions.Abstractions";

    private readonly AssemblyDependencyResolver _resolver = new(assemblyPath);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (string.Equals(assemblyName.Name, AbstractionsAssemblyName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var resolvedPath = _resolver.ResolveAssemblyToPath(assemblyName);
        if (resolvedPath is null)
        {
            return null;
        }

        using var stream = File.OpenRead(resolvedPath);
        return LoadFromStream(stream);
    }
}
