using System.Net.WebSockets;

namespace WebSocketApp.Services
{
    public interface IWebSocketService
    {
        void AddConnection(string connectionId, WebSocket webSocket);
        void RemoveConnection(string connectionId);
        Task BroadcastAsync(object data, string? excludeConnectionId = null);
        Task SendMessageAsync(string connectionId, object data);
        int GetConnectionCount();
        IEnumerable<string> GetConnectionIds();
    }
}
