using Microsoft.Extensions.Configuration;
using ProxyShmoxy.Common;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace ProxyShmoxy.Agent
{
    class Program
    {

        const int StartIpRange = 10;
        const int MaxNumberOfHosts = 256 - StartIpRange;

        private const int HttpsPort = 443;
        private const string HostsFilePath = @"C:\Windows\System32\drivers\etc\hosts";
        private const string ProxyShmoxyHostsMarker = "added by ProxyShmoxy";

        private static readonly IConfiguration Configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables()
                .AddCommandLine(Environment.GetCommandLineArgs())
                .Build();

        private static readonly Uri ProxyServerWsEndpoint = new Uri($"wss://{Configuration["ProxyHost"]}/proxy");

        static async Task Main()
        {
            ConsoleHelper.DisableQuickEdit();

            var HostsToProxy = Configuration.GetSection("HostsToProxy").Get<IReadOnlyList<string>>() ??
                throw new ArgumentNullException("HostsToProxy", "Invalid configuration");

            HostsToProxy = HostsToProxy.Distinct().Order().ToArray();

            if (HostsToProxy.Count > 200)
            {
                throw new Exception($"The max number of hosts is {MaxNumberOfHosts}");
            }

            var localIpToHost = new Dictionary<string, string>();

            for (int i = 0; i < HostsToProxy!.Count; i++)
            {
                var ip = $"127.0.0.{i + StartIpRange}";
                var host = HostsToProxy[i];

                localIpToHost[ip] = host;

                await Console.Out.WriteLineAsync($"{ip} {host}");
            }

            PatchHostsFile(localIpToHost);

            await Console.Out.WriteLineAsync();

            var listener = new TcpListener(IPAddress.Any, HttpsPort);

            try
            {
                listener.Start();
            }
            catch
            {
                await Console.Out.WriteLineAsync("Did not manage to start TCP listener");
                throw;
            }

            Console.WriteLine($"Listening on port {HttpsPort}");

            await MinimizeConsole();

            await Console.Out.WriteLineAsync();

            try
            {
                while (true)
                {
                    var client = await listener.AcceptTcpClientAsync();

                    var targetHost = await TryGetTargetHost(localIpToHost, client);

                    if (targetHost == null)
                    {
                        _ = Task.Run(() => CloseConnection(client));

                        continue;
                    }

                    Console.WriteLine($"New connection accepted. Target host  {targetHost}");

                    _ = Task.Run(() => Handle(client, targetHost));
                }
            }
            catch
            {
                await Console.Out.WriteLineAsync("Fatal error in working loop");

                throw;
            }


        }

        private static async Task MinimizeConsole()
        {
            await Task.Delay(2000);

            ConsoleHelper.MinimizeConsole();
        }

        private static void PatchHostsFile(Dictionary<string, string> localIpToHost)
        {
            try
            {
                var lines = File.ReadAllLines(HostsFilePath).ToList();

                lines = lines
                    .Where(line =>
                       line.TrimStart().StartsWith("#")
                       || !localIpToHost.Keys.Any(ip => line.Contains(ip, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                foreach (var kvp in localIpToHost)
                {
                    lines.Add($"{kvp.Key}\t{kvp.Value} # {ProxyShmoxyHostsMarker}\"");
                }

                File.WriteAllLines(HostsFilePath, lines);

                AppDomain.CurrentDomain.ProcessExit += (_, _) => CleanUpHostsFile();

                Console.WriteLine();

                Console.WriteLine("hosts file patched successfuly");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Did not manage to patch hosts file. Patch it manually" + ex);
            }
        }

        private static void CleanUpHostsFile()
        {
            try
            {
                var lines = File.ReadAllLines(HostsFilePath).ToList();

                lines = lines
                    .Where(line => !line.Contains(ProxyShmoxyHostsMarker, StringComparison.OrdinalIgnoreCase))
                    .ToList();


                File.WriteAllLines(HostsFilePath, lines);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Did not manage to clean up hosts file. Clean it manually" + ex);
            }

        }

        private static void CloseConnection(TcpClient client)
        {
            try
            {
                client.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while closing connection " + ex);
            }
        }

        private static async Task<string?> TryGetTargetHost(Dictionary<string, string> map, TcpClient client)
        {
            var proxyAddress = (client.Client.LocalEndPoint as IPEndPoint)?.Address.ToString();

            if (proxyAddress == null)
            {
                await Console.Out.WriteLineAsync(
                    $"Did not manage to get proxy address. LocalEndPoint: {client.Client.LocalEndPoint?.ToString() ?? "null"}");

                return null;
            };


            if (map.TryGetValue(proxyAddress, out var targetHost))
            {
                return targetHost;
            }
            else
            {
                await Console.Out.WriteLineAsync($"Unable to map proxy address. ProxyAddress: {proxyAddress}");

                return null;
            }
        }

        static async Task Handle(TcpClient clientTcpClient, string targetHost)
        {
            try
            {
                var clientStream = clientTcpClient.GetStream();

                using var serverWebSocket = new ClientWebSocket();

                await serverWebSocket.ConnectAsync(ProxyServerWsEndpoint, CancellationToken.None);

                var message = JsonSerializer.Serialize(new Message(targetHost));

                var messageData = Encoding.UTF8.GetBytes(message);

                await serverWebSocket.SendAsync(messageData.AsMemory(), WebSocketMessageType.Text, true, default);

                await DataTransitHelpers.RunDataTransfer(clientStream, serverWebSocket);

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while connection handling. " + ex);
            }
            finally
            {
                CloseConnection(clientTcpClient);
                await Console.Out.WriteLineAsync("Connection closed " + targetHost);
            }
        }


    }
}
