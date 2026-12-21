using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Booking.Services;

public class BookingNotificationService
{
    private readonly ConcurrentDictionary<
        string,
        ConcurrentDictionary<Guid, WebSocket>> _subscriptions = new();

    // Subscribe a WebSocket client to a resource.
    public async Task SubscribeAsync(
        string resourceId,
        WebSocket socket)
    {
        var clients = _subscriptions.GetOrAdd(
            resourceId,
            _ => new ConcurrentDictionary<Guid, WebSocket>());

        var clientId = Guid.NewGuid();

        clients.TryAdd(clientId, socket);

        await SendAsync(socket, new
        {
            type = "subscription_ack",
            resourceId,
            message = "Successfully subscribed to resource updates."
        });

        var buffer = new byte[4096];

        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                    break;
            }
        }
        catch (WebSocketException)
        {
            // The client disconnected unexpectedly.
        }
        finally
        {
            clients.TryRemove(clientId, out _);

            if (socket.State == WebSocketState.Open ||
                socket.State == WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Subscription ended.",
                    CancellationToken.None);
            }

            if (clients.IsEmpty)
            {
                _subscriptions.TryRemove(resourceId, out _);
            }
        }
    }

    // Notify all clients subscribed to a resource.
    public async Task NotifyAsync(
        string resourceId,
        string transactionId,
        string eventType,
        int remainingCapacity)
    {
        if (!_subscriptions.TryGetValue(resourceId, out var clients))
            return;

        var message = new
        {
            transactionId,
            resourceId,
            eventType,
            remainingCapacity
        };

        var disconnectedClients = new List<Guid>();

        foreach (var client in clients)
        {
            if (client.Value.State != WebSocketState.Open)
            {
                disconnectedClients.Add(client.Key);
                continue;
            }

            try
            {
                await SendAsync(client.Value, message);
            }
            catch (WebSocketException)
            {
                disconnectedClients.Add(client.Key);
            }
        }

        foreach (var clientId in disconnectedClients)
        {
            clients.TryRemove(clientId, out _);
        }
    }

    // Send a JSON message to a WebSocket client.
    private static async Task SendAsync(
        WebSocket socket,
        object message)
    {
        var json = JsonSerializer.Serialize(message);

        var bytes = Encoding.UTF8.GetBytes(json);

        await socket.SendAsync(
            new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text,
            true,
            CancellationToken.None);
    }
}