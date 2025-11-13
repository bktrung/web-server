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
        var stream = new NetworkStream(_socket);
        var reader = new StreamReader(stream, Encoding.ASCII);

        var requestBuilder = new WRequestBuilder();

        var requestLineString = await reader.ReadLineAsync(cancellationToken);
        _logger.LogInformation(requestLineString);

        if (string.IsNullOrEmpty(requestLineString) ||
            !RequestLineParser.TryParse(requestLineString, out var requestLine) ||
            requestLine == null)
            return requestBuilder.Build();
        
        requestBuilder.Url = requestLine.Url;
        requestBuilder.HttpVersion = requestLine.Version;
        
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        while (!string.IsNullOrEmpty(headerLine))
        {
            _logger.LogInformation(headerLine);
            if (HeaderLine.TryParse(headerLine, out var header))
            {
                requestBuilder.AddHeader(header!);
            }

            headerLine = await reader.ReadLineAsync(cancellationToken);
        }
        
        return requestBuilder.Build();
    }
}