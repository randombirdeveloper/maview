using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using RemoteDesk.Domain;
using RemoteDesk.Infrastructure;

namespace RemoteDesk.Transport;

public sealed class WebSocketSignalingClient : AsyncDisposableBase, ISignalingClient, IDisposable
{
    private readonly WebSocketSignalingOptions _options;
    private readonly HttpClient _httpClient;
    private readonly Channel<SignalingMessage> _incoming = Channel.CreateBounded<SignalingMessage>(new BoundedChannelOptions(64)
    {
        SingleReader = false,
        SingleWriter = true,
        FullMode = BoundedChannelFullMode.Wait
    });
    private readonly ClientWebSocket _webSocket = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly Lock _sync = new();
    private Task? _receiveTask;

    public WebSocketSignalingClient(WebSocketSignalingOptions options, HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(httpClient);
        _options = options;
        _httpClient = httpClient;
    }

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public async ValueTask RegisterPeerAsync(PeerId localPeerId, string endpointAddress, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(endpointAddress);
        var payload = new { peerId = localPeerId.Value, endpoint = endpointAddress };
        var registerUri = new Uri(_options.ServerUri, "/v1/peers/register");
        using var response = await _httpClient.PostAsJsonAsync(registerUri, payload, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await EnsureConnectedAsync(localPeerId, cancellationToken).ConfigureAwait(false);
        State = ConnectionState.Connected;
    }

    public async ValueTask<string?> ResolvePeerEndpointAsync(PeerId targetPeerId, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        var resolveUri = new Uri(_options.ServerUri, $"/v1/peers/resolve?peerId={Uri.EscapeDataString(targetPeerId.Value)}");
        using var response = await _httpClient.GetAsync(resolveUri, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var entry = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
        return entry.TryGetProperty("Endpoint", out var ep) ? ep.GetString() : null;
    }

    public async ValueTask SendSignalAsync(SignalingMessage message, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(message);
        var dto = new SignalingEnvelopeDto
        {
            Kind = message.Kind,
            SourcePeer = message.SourcePeer.Value,
            TargetPeer = message.TargetPeer.Value,
            Payload = message.Payload
        };
        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(dto);
        await _webSocket.SendAsync(jsonBytes, WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
        State = ConnectionState.Signaling;
    }

    public ValueTask<SignalingMessage> ReceiveSignalAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        return _incoming.Reader.ReadAsync(cancellationToken);
    }

    public void Dispose()
    {
        DisposeManaged();
    }

    protected override async ValueTask DisposeManagedAsync()
    {
        State = ConnectionState.Disconnected;
        await _cts.CancelAsync().ConfigureAwait(false);
        if (_receiveTask is not null)
        {
            try
            {
                await _receiveTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        DisposeManaged();
    }

    private void DisposeManaged()
    {
        _incoming.Writer.TryComplete();
        _webSocket.Dispose();
        _cts.Dispose();
    }

    private async Task EnsureConnectedAsync(PeerId localPeerId, CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if (_receiveTask is not null)
            {
                return;
            }
        }

        var wsUri = BuildWebSocketUri(localPeerId);
        await _webSocket.ConnectAsync(wsUri, cancellationToken).ConfigureAwait(false);
        lock (_sync)
        {
            _receiveTask ??= Task.Run(() => ReceiveLoopAsync(_cts.Token), CancellationToken.None);
        }
    }

    private Uri BuildWebSocketUri(PeerId localPeerId)
    {
        var builder = new UriBuilder(_options.ServerUri);
        builder.Scheme = builder.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ? "wss" : "ws";
        builder.Path = "/v1/signals/ws";
        builder.Query = $"peerId={Uri.EscapeDataString(localPeerId.Value)}";
        return builder.Uri;
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        while (!cancellationToken.IsCancellationRequested)
        {
            var result = await _webSocket.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                break;
            }

            var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
            ProcessReceivedText(json);
        }
    }

    private void ProcessReceivedText(string json)
    {
        var dto = JsonSerializer.Deserialize<SignalingEnvelopeDto>(json);
        if (dto is null)
        {
            return;
        }

        var msg = new SignalingMessage(dto.Kind, new PeerId(dto.SourcePeer), new PeerId(dto.TargetPeer))
        {
            Payload = dto.Payload
        };
        _incoming.Writer.TryWrite(msg);
    }
}
