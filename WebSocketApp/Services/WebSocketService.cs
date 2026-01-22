using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text;

namespace WebSocketApp.Services
{
    public class WebSocketService : IWebSocketService
    {
        private readonly ConcurrentDictionary<string, WebSocket> _connections = new();
        private readonly ILogger<WebSocketService> _logger;

        public WebSocketService(ILogger<WebSocketService> logger)
        {
            _logger = logger;
        }

        public void AddConnection(string connectionId, WebSocket webSocket)
        {
            if (_connections.TryAdd(connectionId, webSocket))
            {
                _logger.LogInformation("Connection added: {ConnectionId}. Total: {Count}",
                    connectionId, _connections.Count);
            }
        }

        public void RemoveConnection(string connectionId)
        {
            if (_connections.TryRemove(connectionId, out _))
            {
                _logger.LogInformation("Connection removed: {ConnectionId}. Total: {Count}",
                    connectionId, _connections.Count);
            }
        }

        public async Task BroadcastAsync(object data, string? excludeConnectionId = null)
        {
            var json = JsonSerializer.Serialize(data);
            var bytes = Encoding.UTF8.GetBytes(json);

            var tasks = _connections
                .Where(c => c.Key != excludeConnectionId && c.Value.State == WebSocketState.Open)
                .Select(c => SendBytesAsync(c.Value, bytes));

            await Task.WhenAll(tasks);

            _logger.LogInformation("Broadcast message sent to {Count} connections", tasks.Count());
        }

        public async Task SendMessageAsync(string connectionId, object data)
        {
            if (_connections.TryGetValue(connectionId, out var webSocket))
            {
                if (webSocket.State == WebSocketState.Open)
                {
                    var json = JsonSerializer.Serialize(data);
                    var bytes = Encoding.UTF8.GetBytes(json);
                    await SendBytesAsync(webSocket, bytes);
                }
            }
        }

        private async Task SendBytesAsync(WebSocket webSocket, byte[] bytes)
        {
            try
            {
                await webSocket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message to WebSocket");
            }
        }

        public int GetConnectionCount() => _connections.Count;

        public IEnumerable<string> GetConnectionIds() => _connections.Keys;
    }

    // WebSocket Handler
    public class WebSocketHandler
    {
        private readonly WebSocketService _manager;
        private readonly ILogger<WebSocketHandler> _logger;

        public WebSocketHandler(IWebSocketService manager, ILogger<WebSocketHandler> logger)
        {
            _manager = (WebSocketService)manager;
            _logger = logger;
        }

        public async Task HandleWebSocketAsync(HttpContext context)
        {
            var webSocket = await context.WebSockets.AcceptWebSocketAsync();
            var connectionId = Guid.NewGuid().ToString();

            _logger.LogInformation("Client connected: {ConnectionId}", connectionId);
            _manager.AddConnection(connectionId, webSocket);

            try
            {
                // Send welcome message
                await _manager.SendMessageAsync(connectionId, new
                {
                    type = "welcome",
                    connectionId,
                    message = "Connected to WebSocket server",
                    timestamp = DateTime.UtcNow
                });

                // Notify others
                await _manager.BroadcastAsync(new
                {
                    type = "user_joined",
                    connectionId,
                    message = $"User {connectionId} joined",
                    activeConnections = _manager.GetConnectionCount()
                }, connectionId);

                // Handle messages
                await ReceiveMessagesAsync(webSocket, connectionId);
            }
            finally
            {
                _manager.RemoveConnection(connectionId);

                await _manager.BroadcastAsync(new
                {
                    type = "user_left",
                    connectionId,
                    message = $"User {connectionId} left",
                    activeConnections = _manager.GetConnectionCount()
                });

                _logger.LogInformation("Client disconnected: {ConnectionId}", connectionId);
            }
        }

        private async Task ReceiveMessagesAsync(WebSocket webSocket, string connectionId)
        {
            var buffer = new byte[1024 * 4];

            try
            {
                var result = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None);

                while (!result.CloseStatus.HasValue)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    _logger.LogInformation("Received from {ConnectionId}: {Message}", connectionId, message);

                    await ProcessMessageAsync(webSocket, connectionId, message);

                    result = await webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        CancellationToken.None);
                }

                await webSocket.CloseAsync(
                    result.CloseStatus.Value,
                    result.CloseStatusDescription,
                    CancellationToken.None);
            }
            catch (WebSocketException ex)
            {
                _logger.LogError(ex, "WebSocket error for {ConnectionId}", connectionId);
            }
        }

        private async Task ProcessMessageAsync(WebSocket webSocket, string connectionId, string message)
        {
            try
            {
                var data = JsonSerializer.Deserialize<JsonElement>(message);
                var messageType = data.GetProperty("type").GetString();

                switch (messageType)
                {
                    case "ping":
                        await _manager.SendMessageAsync(connectionId, new
                        {
                            type = "pong",
                            timestamp = DateTime.UtcNow
                        });
                        break;

                    case "broadcast":
                        var content = data.GetProperty("content").GetString();
                        await _manager.BroadcastAsync(new
                        {
                            type = "message",
                            from = connectionId,
                            content,
                            timestamp = DateTime.UtcNow
                        }, connectionId);
                        break;

                    case "echo":
                        await _manager.SendMessageAsync(connectionId, new
                        {
                            type = "echo",
                            originalMessage = message,
                            timestamp = DateTime.UtcNow
                        });
                        break;

                    default:
                        await _manager.SendMessageAsync(connectionId, new
                        {
                            type = "error",
                            message = $"Unknown message type: {messageType}"
                        });
                        break;
                }
            }
            catch (JsonException)
            {
                await _manager.SendMessageAsync(connectionId, new
                {
                    type = "error",
                    message = "Invalid JSON format"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message from {ConnectionId}", connectionId);
            }
        }
    }
}
