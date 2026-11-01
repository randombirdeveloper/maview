using System.Net;
using System.Text.Json;
using RemoteDesk.Domain;
using RemoteDesk.Transport;
using Shouldly;
using Xunit;

namespace RemoteDesk.Leak.Tests;

public sealed class WebSocketSignalingClientTests
{
    private static readonly ConfigurableHttpMessageHandler SharedHandler = new()
    {
        Responder = _ => new HttpResponseMessage(HttpStatusCode.NotFound)
    };
    private static readonly HttpClient SharedClient = new(SharedHandler);

    [Fact]
    public void Constructor_WhenNullArguments_ThrowsArgumentNullException()
    {
        var options = new WebSocketSignalingOptions(new Uri("http://localhost:8443"));
        Should.Throw<ArgumentNullException>(() =>
        {
            using var _ = new WebSocketSignalingClient(null!, SharedClient);
        });
        Should.Throw<ArgumentNullException>(() =>
        {
            using var _ = new WebSocketSignalingClient(options, null!);
        });
    }

    [Fact]
    public async Task InitialState_IsDisconnected_AndDisposesCleanly()
    {
        var options = new WebSocketSignalingOptions(new Uri("http://localhost:8443"));
        await using var client = new WebSocketSignalingClient(options, SharedClient);
        client.State.ShouldBe(ConnectionState.Disconnected);
    }

    [Fact]
    public async Task ResolvePeerEndpointAsync_WhenFound_ReturnsEndpointAddress()
    {
        var ct = TestContext.Current.CancellationToken;
        SharedHandler.Responder = _ =>
        {
            var content = JsonSerializer.Serialize(new { Endpoint = "192.168.1.50:49180" });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(content)
            };
        };
        var options = new WebSocketSignalingOptions(new Uri("http://localhost:8443"));
        await using var client = new WebSocketSignalingClient(options, SharedClient);

        var resolved = await client.ResolvePeerEndpointAsync(new PeerId("482 910 337"), ct);
        resolved.ShouldBe("192.168.1.50:49180");
    }

    [Fact]
    public async Task ResolvePeerEndpointAsync_WhenNotFound_ReturnsNull()
    {
        var ct = TestContext.Current.CancellationToken;
        SharedHandler.Responder = _ => new HttpResponseMessage(HttpStatusCode.NotFound);
        var options = new WebSocketSignalingOptions(new Uri("http://localhost:8443"));
        await using var client = new WebSocketSignalingClient(options, SharedClient);

        var resolved = await client.ResolvePeerEndpointAsync(new PeerId("000 000 000"), ct);
        resolved.ShouldBeNull();
    }

    private sealed class ConfigurableHttpMessageHandler : HttpMessageHandler
    {
        public required Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(Responder(request));
    }
}
