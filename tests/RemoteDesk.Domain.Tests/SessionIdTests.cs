using Shouldly;
using Xunit;

namespace RemoteDesk.Domain.Tests;

public sealed class SessionIdTests
{
    [Fact]
    public void CreateNew_WhenCalledTwice_ProducesUniqueIdentifiers()
    {
        var first = SessionId.CreateNew();
        var second = SessionId.CreateNew();

        first.ShouldNotBe(second);
    }

    [Fact]
    public void Constructor_WhenEmptyGuidProvided_ThrowsArgumentException()
    {
        Should.Throw<ArgumentException>(() => new SessionId(Guid.Empty));
    }

    [Fact]
    public void Parse_WhenFormattedFromExistingId_RoundTripsValue()
    {
        var original = SessionId.CreateNew();

        var parsed = SessionId.Parse(original.ToString());

        parsed.ShouldBe(original);
    }
}
