using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SDK;
using Server;
using Xunit;

namespace WebServer.Tests;

public class IntegrationTests
{
    [Fact(Timeout = 20000)]
    public async Task Server_Should_Serve_Index_And_404_Missing()
    {
        using var dir = new TempDir();
        var indexHtml = "<html><body>It works</body></html>";
        await File.WriteAllTextAsync(Path.Combine(dir.Path, "index.html"), indexHtml, Encoding.UTF8);

        var port = GetFreeTcpPort();

        using var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddHostedService<Worker>();
                services.AddSingleton(new WebServerOptions
                {
                    IPAddress = "127.0.0.1",
                    Port = port,
                    WebRoot = dir.Path
                });
                services.AddSingleton<IRequestReaderFactory>(sp => new RequestReaderFactory(sp.GetRequiredService<ILoggerFactory>()));
                services.AddSingleton<IResponseWriterFactory>(sp => new ResponseWriterFactory(sp.GetRequiredService<ILoggerFactory>()));
            })
            .Build();

        var runTask = host.StartAsync();
        await Task.Delay(200); // brief delay to ensure listening

        // GET /
        var response = await RawHttpGetAsync("127.0.0.1", port, "/");
        response.Headers.Should().Contain(h => h.StartsWith("Content-Length:"));
        response.StatusLine.Should().Contain("200");
        Encoding.UTF8.GetString(response.Body).Should().Be(indexHtml);

        // GET /missing
        var response404 = await RawHttpGetAsync("127.0.0.1", port, "/missing");
        response404.StatusLine.Should().Contain("404");

        await host.StopAsync();
        await runTask;
    }

    private static int GetFreeTcpPort()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private sealed record RawHttpResponse(string StatusLine, List<string> Headers, byte[] Body);

    private static async Task<RawHttpResponse> RawHttpGetAsync(string host, int port, string path)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port);
        await using var stream = client.GetStream();
        var request = $"GET {path} HTTP/1.1\r\nHost: {host}\r\nConnection: close\r\n\r\n";
        var reqBytes = Encoding.ASCII.GetBytes(request);
        await stream.WriteAsync(reqBytes);

        using var reader = new StreamReader(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var statusLine = await reader.ReadLineAsync();
        var headers = new List<string>();
        var line = await reader.ReadLineAsync();
        while (!string.IsNullOrEmpty(line))
        {
            headers.Add(line!);
            line = await reader.ReadLineAsync();
        }

        int contentLength = 0;
        foreach (var h in headers)
        {
            if (h.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
            {
                var v = h.Split(':', 2)[1].Trim();
                int.TryParse(v, out contentLength);
                break;
            }
        }

        var body = new byte[contentLength];
        var total = 0;
        while (total < contentLength)
        {
            var read = await stream.ReadAsync(body.AsMemory(total));
            if (read == 0) break;
            total += read;
        }

        return new RawHttpResponse(statusLine ?? string.Empty, headers, body);
    }
}
