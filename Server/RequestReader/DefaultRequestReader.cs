using System.Net.Sockets;
using System.Text;
using SDK;

namespace Server.RequestReader;

public class DefaultRequestReader : IRequestReader
{
    private readonly ILogger<DefaultRequestReader> _logger;
    private readonly Socket _socket;
    
    public DefaultRequestReader(ILogger<DefaultRequestReader> logger, Socket socket)
    {
        _logger = logger;
        _socket = socket;
    }
    
    public async Task<WRequest> ReadRequestAsync(CancellationToken cancellationToken)
    {
        // Do not take ownership of the socket stream; Worker disposes the socket.
        await using var stream = new NetworkStream(_socket, ownsSocket: false);
        using var reader = new StreamReader(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, leaveOpen: true);

        var requestBuilder = new WRequestBuilder();

        string? requestLineString;
        try
        {
            requestLineString = await reader.ReadLineAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read request line");
            return requestBuilder.Build();
        }
        if (!string.IsNullOrEmpty(requestLineString)) _logger.LogInformation(requestLineString);

        if (string.IsNullOrEmpty(requestLineString) ||
            !RequestLineParser.TryParse(requestLineString, out var requestLine) ||
            requestLine == null)
            return requestBuilder.Build();
        
        requestBuilder.Url = requestLine.Url;
        requestBuilder.HttpVersion = requestLine.Version;
        
        // Basic header safety limits
        const int maxHeaderLines = 100;
        int headerCount = 0;
        string? headerLine = await reader.ReadLineAsync(cancellationToken);
        while (!string.IsNullOrEmpty(headerLine))
        {
            _logger.LogInformation(headerLine);
            if (HeaderLine.TryParse(headerLine, out var header))
            {
                requestBuilder.AddHeader(header!);
            }

            headerCount++;
            if (headerCount >= maxHeaderLines)
            {
                _logger.LogWarning("Header limit reached: {Count}", headerCount);
                break;
            }

            headerLine = await reader.ReadLineAsync(cancellationToken);
        }
        
        return requestBuilder.Build();
    }
}