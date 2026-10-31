using System.Reflection;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace RemoteDesk.Architecture.Tests;

public sealed class TypeDesignTests
{
    public static TheoryData<string> ProductionAssemblies => new()
    {
        "RemoteDesk.Domain",
        "RemoteDesk.Application",
        "RemoteDesk.Infrastructure",
        "RemoteDesk.Capture",
        "RemoteDesk.Input",
        "RemoteDesk.Transport",
        "RemoteDesk.Security",
        "RemoteDesk.Sessions",
        "RemoteDesk.Localization",
        "RemoteDesk.Theming",
        "RemoteDesk.Extensions.Abstractions",
        "RemoteDesk.Extensions.Host",
        "RemoteDesk.Desktop",
        "RemoteDesk.Extension.Chat",
        "RemoteDesk.Extension.FileTransfer"
    };

    [Theory]
    [MemberData(nameof(ProductionAssemblies))]
    public void ConcreteClasses_WhenNotAbstract_AreSealed(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);

        var result = Types.InAssembly(assembly)
            .That()
            .AreClasses()
            .And()
            .AreNotAbstract()
            .And()
            .DoNotHaveNameStartingWith("<")
            .Should()
            .BeSealed()
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(ProductionAssemblies))]
    public void Types_WhenChecked_NeverUseForbiddenSuffixes(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveNameEndingWith("Manager", StringComparison.Ordinal)
            .And()
            .HaveNameEndingWith("Helper", StringComparison.Ordinal)
            .And()
            .HaveNameEndingWith("Util", StringComparison.Ordinal)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }
}
