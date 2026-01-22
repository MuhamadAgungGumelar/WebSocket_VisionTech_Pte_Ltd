using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebSocketApp.Services;

namespace WebSocketApp.Controllers
{
    /// <summary>
    /// WebSocket management controller
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class WebSocketController : ControllerBase
    {
        private readonly IWebSocketService _manager;
        private readonly ILogger<WebSocketController> _logger;

        public WebSocketController(IWebSocketService manager, ILogger<WebSocketController> logger)
        {
            _manager = manager;
            _logger = logger;
        }

        /// <summary>
        /// Get active WebSocket connections
        /// </summary>
        /// <returns>Connection information</returns>
        [HttpGet("connections")]
        public IActionResult GetConnections()
        {
            return Ok(new
            {
                activeConnections = _manager.GetConnectionCount(),
                connectionIds = _manager.GetConnectionIds(),
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Send message to specific connection
        /// </summary>
        /// <param name="connectionId">Connection ID</param>
        /// <param name="request">Message content</param>
        /// <returns>Status</returns>
        [HttpPost("send/{connectionId}")]
        public async Task<IActionResult> SendMessage(
            string connectionId,
            [FromBody] SendMessageRequest request)
        {
            try
            {
                await _manager.SendMessageAsync(connectionId, new
                {
                    type = "admin_message",
                    content = request.Content,
                    timestamp = DateTime.UtcNow
                });

                return Ok(new
                {
                    success = true,
                    message = $"Message sent to {connectionId}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message to {ConnectionId}", connectionId);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to send message"
                });
            }
        }

        /// <summary>
        /// Broadcast message to all connections
        /// </summary>
        /// <param name="request">Message content</param>
        /// <returns>Status</returns>
        [HttpPost("broadcast")]
        public async Task<IActionResult> Broadcast([FromBody] SendMessageRequest request)
        {
            try
            {
                await _manager.BroadcastAsync(new
                {
                    type = "admin_broadcast",
                    content = request.Content,
                    timestamp = DateTime.UtcNow
                });

                return Ok(new
                {
                    success = true,
                    message = $"Message broadcasted to {_manager.GetConnectionCount()} connections"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error broadcasting message");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to broadcast message"
                });
            }
        }
    }

    /// <summary>
    /// Health check controller
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly IWebSocketService _manager;

        public HealthController(IWebSocketService manager)
        {
            _manager = manager;
        }

        /// <summary>
        /// Health check endpoint
        /// </summary>
        /// <returns>Service health status</returns>
        [HttpGet]
        public IActionResult Check()
        {
            return Ok(new
            {
                status = "healthy",
                service = "WebSocket Server",
                activeConnections = _manager.GetConnectionCount(),
                timestamp = DateTime.UtcNow,
                version = "1.0.0"
            });
        }
    }

    // Request model
    public class SendMessageRequest
    {
        public string Content { get; set; } = string.Empty;
    }
}