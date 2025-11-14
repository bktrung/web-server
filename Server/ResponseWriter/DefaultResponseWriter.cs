using System.Net.Sockets;
using System.Text;
using SDK;

namespace Server.ResponseWriter;

public class DefaultResponseWriter : IResponseWriter
{
    private readonly ILogger<DefaultResponseWriter> _logger;
    private readonly Socket _socket;

    public DefaultResponseWriter(ILogger<DefaultResponseWriter> logger, Socket socket)
    {
        _logger = logger;
        _socket = socket;
    }

    public async Task SendResponseAsync(WResponse response)
    {
        // Do not dispose the socket here; Worker closes it.
        await using var stream = new NetworkStream(_socket, ownsSocket: false);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true);
        writer.NewLine = "\r\n";
        writer.AutoFlush = false;

        if (response.ContentLength > 0 && response.ResponseBodyWriter is NullResponseBodyWriter)
        {
            _logger.LogWarning("Response has Content-Length {Length} but Null body writer", response.ContentLength);
        }

        var reasonPhrase = string.IsNullOrEmpty(response.ReasonPhrase)
            ? HttpReasonPhrase.GetByCode(response.StatusCode)
            : response.ReasonPhrase;

        await writer.WriteLineAsync($"{response.HttpVersion} {(int)response.StatusCode} {reasonPhrase}");
        await writer.WriteLineAsync($"Content-Length: {response.ContentLength}");
        if (!string.IsNullOrEmpty(response.ContentType))
            await writer.WriteLineAsync($"Content-Type: {response.ContentType}");
        await writer.WriteLineAsync("Connection: close");
        await writer.WriteLineAsync(); // blank line between headers and body
        await writer.FlushAsync();

        if (response.ContentLength > 0)
        {
            await response.ResponseBodyWriter.WriteAsync(stream);
        }

        await stream.FlushAsync();
    }
}