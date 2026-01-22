# C# WebSocket Server – Technical Assignment

## Overview
This repository contains a **WebSocket server application built with C# (.NET 8)** as part of the Full Stack Developer technical assignment for **VisionTech Pte Ltd**.

The purpose of this project is to demonstrate:
- Real-time, bidirectional communication
- Stateful connection handling
- WebSocket lifecycle management
- Linux / WSL compatibility

---

## What This Project Demonstrates
- Persistent WebSocket connections
- Server → Client push (broadcast)
- Client → Server messaging
- Connection state management
- REST endpoints to manage WebSocket connections

---

## Tech Stack
- .NET 8.0
- ASP.NET Core
- Native WebSocket API (`System.Net.WebSockets`)
- Dependency Injection
- Concurrent collections for thread safety
- ILogger for structured logging

---

## Project Structure
```
WebSocketApp/
├── Controllers/
│   └── WebSocketController.cs
├── Services/
│   ├── IWebSocketService.cs
│   ├── WebSocketService.cs
│   └── WebSocketHandler.cs
├── Program.cs
├── appsettings.json
├── WebSocketApp.csproj
└── README.md
```

---

## Prerequisites

- Windows with **WSL Ubuntu** enabled
- Internet connection

---

## Running on WSL Ubuntu

### 1. Install .NET 8 SDK on WSL
```bash
wget https://dot.net/v1/dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 8.0
```

Add .NET to PATH:
```bash
echo 'export DOTNET_ROOT=$HOME/.dotnet' >> ~/.bashrc
echo 'export PATH=$PATH:$DOTNET_ROOT:$DOTNET_ROOT/tools' >> ~/.bashrc
source ~/.bashrc
```

Verify installation:
```bash
dotnet --version
```

### 2. Navigate to project folder
```bash
cd "your directory file"
```

### 3. Run application
```bash
dotnet run
```

---

- .NET 8 SDK
- Linux / macOS / Windows (WSL Ubuntu)

Verify:
```bash
dotnet --version
```

---

## Running the WebSocket Server

```bash
cd WebSocketApp
dotnet run --urls "http://0.0.0.0:5001"
```

### Available Endpoints
- WebSocket Endpoint: `ws://localhost:5001/ws`
- Health Check: `http://localhost:5001/api/health`
- Active Connections: `http://localhost:5001/api/websocket/connections`

---

## WebSocket Message Types

### Ping / Pong
Client:
```json
{"type":"ping"}
```
Server:
```json
{"type":"pong","timestamp":"..."}
```

---

### Broadcast Message
Client:
```json
{
  "type": "broadcast",
  "content": "Hello everyone"
}
```

Server pushes message to **all connected clients**:
```json
{
  "type": "message",
  "from": "<connectionId>",
  "content": "Hello everyone",
  "timestamp": "..."
}
```

---

### Echo Message
Client:
```json
{"type":"echo"}
```

Server:
```json
{
  "type": "echo",
  "originalMessage": "...",
  "timestamp": "..."
}
```

---

## Testing the WebSocket

### Using Browser Console
```javascript
const ws = new WebSocket('ws://localhost:5001/ws');

ws.onopen = () => {
  console.log('Connected');
  ws.send(JSON.stringify({ type: 'ping' }));
};

ws.onmessage = (e) => console.log(JSON.parse(e.data));
```

---

### Using websocat (CLI)
```bash
sudo apt install websocat
websocat ws://localhost:5001/ws
```

Send messages:
```json
{"type":"ping"}
{"type":"broadcast","content":"Hello World"}
```

---

## REST API for WebSocket Management

### Get Active Connections
```bash
curl http://localhost:5001/api/websocket/connections
```

### Broadcast From Server
```bash
curl -X POST http://localhost:5001/api/websocket/broadcast \
  -H "Content-Type: application/json" \
  -d '{"content":"Server announcement"}'
```

---

## Key Concepts Demonstrated
- WebSocket lifecycle: connect → message → disconnect
- Stateful connections
- Event-driven communication
- Thread-safe connection storage

---

## Author
**Muhamad Agung Gumelar**

Technical Assignment – VisionTech Pte Ltd

