using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace DocShare.IntegrationTests.Infrastructure;

/// <summary>A browser tab with a real WebSocket to the hub. It keeps every event until a test asks for it.</summary>
public sealed class LiveConnection : IAsyncDisposable
{
    private static readonly string[] Events = ["ViewersChanged", "EditorChanged", "ContentChanged", "DocumentSaved", "AccessChanged", "AccessRemoved"];

    private readonly HubConnection _hub;
    private readonly ConcurrentDictionary<string, BlockingCollection<JsonElement>> _events = new();

    private LiveConnection(HubConnection hub)
    {
        _hub = hub;
        foreach (var name in Events)
        {
            var received = _events[name] = [];
            hub.On<JsonElement>(name, received.Add);
        }
    }

    public static async Task<LiveConnection> OpenAsync(DocShareApiFactory factory, TestUser user)
    {
        var token = user.Client.DefaultRequestHeaders.Authorization!.Parameter!;
        var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "documentHub"), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                // Like a browser: the token goes in the address, because a WebSocket can't carry the header.
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var address = new UriBuilder(context.Uri);
                    address.Query = $"{address.Query.TrimStart('?')}&access_token={token}";
                    return await factory.Server.CreateWebSocketClient().ConnectAsync(address.Uri, cancellationToken);
                };
            })
            .Build();
        var connection = new LiveConnection(hub);
        await hub.StartAsync();
        return connection;
    }

    public Task<JsonElement> JoinAsync(Guid id) => _hub.InvokeAsync<JsonElement>("JoinDocument", id);
    public Task LeaveAsync(Guid id) => _hub.InvokeAsync("LeaveDocument", id);
    public Task<JsonElement> StartEditingAsync(Guid id, int version) => _hub.InvokeAsync<JsonElement>("StartEditing", id, version);
    public Task SendChangeAsync(Guid id, string title, string content) => _hub.InvokeAsync("SendChange", id, new { title, content });
    public Task StopEditingAsync(Guid id) => _hub.InvokeAsync("StopEditing", id);

    /// <summary>The next event of this kind, in the order they arrived.</summary>
    public Task<JsonElement> NextAsync(string name) => Task.Run(() =>
        _events[name].TryTake(out var payload, TimeSpan.FromSeconds(10)) ? payload : throw new TimeoutException($"No {name} arrived."));

    public int Waiting(string name) => _events[name].Count;

    public ValueTask DisposeAsync() => _hub.DisposeAsync();
}
