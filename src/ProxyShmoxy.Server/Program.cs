using ProxyShmoxy.Common;
using ProxyShmoxy.Server.Controllers;
using Microsoft.Extensions.Hosting;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text.Json;

namespace ProxyShmoxy.Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();

            var app = builder.Build();

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.UseWebSockets();

            _ = app.Map("/proxy", async context =>
            {
                if (!context.WebSockets.IsWebSocketRequest) return;

                using var agentWebSocket = await context.WebSockets.AcceptWebSocketAsync();

                var buffer = new byte[4024];

                var result = await agentWebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                using var targetTcpClient = new TcpClient();

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var textMessage = System.Text.Encoding.UTF8.GetString(buffer, 0, result.Count);

                    var message = JsonSerializer.Deserialize<Message>(textMessage);

                    await targetTcpClient.ConnectAsync(message!.TargetHost, 443);

                    await Console.Out.WriteLineAsync("Estalish connection to " + message.TargetHost);
                }
                else
                {
                    throw new Exception("Connection should start from message");
                }

                await DataTransitHelpers.RunDataTransfer(targetTcpClient.GetStream(), agentWebSocket);
            });

            app.MapControllers();

            DebugLogger.Log("App start");

            app.Run();
        }
    }
}
