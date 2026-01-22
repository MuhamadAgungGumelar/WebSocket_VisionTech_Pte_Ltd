using WebSocketApp.Services;
using WebSocketApp.Controllers;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddSingleton<IWebSocketService, WebSocketService>();
builder.Services.AddSingleton<WebSocketHandler>();

// Add logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configure WebSocket
var webSocketOptions = new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromMinutes(2)
};
app.UseWebSockets(webSocketOptions);

// Map controllers
app.MapControllers();

// WebSocket middleware
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/ws")
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            var webSocketHandler = context.RequestServices.GetRequiredService<WebSocketHandler>();
            await webSocketHandler.HandleWebSocketAsync(context);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("WebSocket connection required");
        }
    }
    else
    {
        await next();
    }
});

var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("WebSocket Server starting...");
logger.LogInformation("WebSocket endpoint available at: /ws");

app.Run();

public partial class Program { }