using System.Net.Sockets;
using System.Net.WebSockets;

namespace ProxyShmoxy.Common
{
    public static class DataTransitHelpers
    {
        public static async Task FromWebSocketToStream(WebSocket webSocket, Stream stream)
        {
            var buffer = new byte[1024];

            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                switch (result.MessageType)
                {
                    case WebSocketMessageType.Text:

                        await Console.Out.WriteLineAsync("Text messages is not expected");
                        break;

                    case WebSocketMessageType.Binary:

                        await stream.WriteAsync(buffer, 0, result.Count);
                        await stream.FlushAsync();

                        DataStats.AddReceived(result.Count);

                        break;

                    case WebSocketMessageType.Close:
                        await Console.Out.WriteLineAsync("Web socket was closed by server");
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                        break;
                }
            }
        }

        public static async Task FromStreamToWebSocket(Stream from, WebSocket webSocket)
        {
            var buffer = new byte[1024];

            while (true)
            {
                int n = await from.ReadAsync(buffer, 0, buffer.Length);

                if (n == 0) break;

                await webSocket.SendAsync(
                  buffer.AsMemory(0, n),
                  WebSocketMessageType.Binary,
                  true,
                  default);

                DataStats.AddSent(n);
            }
        }

        public static async Task RunDataTransfer(NetworkStream stream, WebSocket WebSocket)
        {
            var fromWebSocketToStreamTask = DataTransitHelpers.FromWebSocketToStream(WebSocket, stream);

            var fromStreamToWebSocketTask = DataTransitHelpers.FromStreamToWebSocket(stream, WebSocket);

            try
            {
                await Task.WhenAll(fromStreamToWebSocketTask, fromWebSocketToStreamTask);
            }
            catch (IOException ex) 
              when (ex.InnerException is SocketException { SocketErrorCode: SocketError.ConnectionAborted })
            {
                await Console.Out.WriteLineAsync($"Connection Aborted");
            }
        }
    }
}
