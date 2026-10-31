using System.Reflection;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace RemoteDesk.Architecture.Tests;

public sealed class LayerDependencyTests
{
    private static readonly string[] ForbiddenForDomain =
    [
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
        "RemoteDesk.Desktop"
    ];

    private static readonly string[] ForbiddenForApplication =
    [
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
        "RemoteDesk.Desktop"
    ];

    [Fact]
    public void Domain_WhenChecked_DependsOnNoOtherProject()
    {
        var assembly = LoadAssembly("RemoteDesk.Domain");

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(ForbiddenForDomain)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Application_WhenChecked_DependsOnlyOnDomain()
    {
        var assembly = LoadAssembly("RemoteDesk.Application");

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(ForbiddenForApplication)
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [InlineData("RemoteDesk.Domain")]
    [InlineData("RemoteDesk.Application")]
    [InlineData("RemoteDesk.Infrastructure")]
    [InlineData("RemoteDesk.Capture")]
    [InlineData("RemoteDesk.Input")]
    [InlineData("RemoteDesk.Transport")]
    [InlineData("RemoteDesk.Security")]
    [InlineData("RemoteDesk.Sessions")]
    [InlineData("RemoteDesk.Localization")]
    [InlineData("RemoteDesk.Theming")]
    [InlineData("RemoteDesk.Extensions.Abstractions")]
    [InlineData("RemoteDesk.Extensions.Host")]
    public void NonDesktopModules_WhenChecked_NeverReferenceDesktop(string assemblyName)
    {
        var assembly = LoadAssembly(assemblyName);

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOn("RemoteDesk.Desktop")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [InlineData("RemoteDesk.Extension.Chat")]
    [InlineData("RemoteDesk.Extension.FileTransfer")]
    public void Extensions_WhenChecked_NeverReferenceHostOrInternalModules(string assemblyName)
    {
        var assembly = LoadAssembly(assemblyName);

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "RemoteDesk.Domain",
                "RemoteDesk.Application",
                "RemoteDesk.Infrastructure",
                "RemoteDesk.Extensions.Host",
                "RemoteDesk.Desktop")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue();
    }

    private static Assembly LoadAssembly(string name) => Assembly.Load(name);
}
