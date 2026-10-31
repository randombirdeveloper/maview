using Shouldly;
using Xunit;

namespace RemoteDesk.Architecture.Tests;

public sealed class RepositorySourceRuleTests
{
    [Fact]
    public void SourceFiles_WhenMeasured_StayWithinThreeHundredLines()
    {
        var root = FindRepositoryRoot();
        var files = EnumerateCheckedFiles(root);

        var oversized = files
            .Where(path => File.ReadAllLines(path).Length > 300)
            .ToList();

        oversized.ShouldBeEmpty();
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "RemoteDesk.sln")))
        {
            current = current.Parent;
        }

        return current?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static IEnumerable<string> EnumerateCheckedFiles(string root) =>
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildArtifact(path));

    private static bool IsBuildArtifact(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
        path.Contains($"{Path.DirectorySeparatorChar}build{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
}
