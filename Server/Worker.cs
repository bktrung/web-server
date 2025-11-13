using System.Net;
using System.Net.Sockets;
using System.Text;
using SDK;
using Server.RequestReader;

namespace Server;

public class Worker : BackgroundService
{
    private readonly WebServerOptions _options;
    private readonly ILogger<Worker> _logger;
    private readonly ILoggerFactory _loggerFactory;

    public Worker(WebServerOptions options, ILogger<Worker> logger, ILoggerFactory loggerFactory)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;
        _loggerFactory = loggerFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var endPoint = new IPEndPoint(
            string.IsNullOrEmpty(_options.IPAddress) ? IPAddress.Any : IPAddress.Parse(_options.IPAddress),
            _options.Port
        );
        
        using var serverSocket = new Socket(
            endPoint.AddressFamily,
            SocketType.Stream,
            ProtocolType.Tcp
        );
        
        serverSocket.Bind(endPoint);
        
        _logger.LogInformation("Listening on {EndPoint}", endPoint);
        
        serverSocket.Listen();

        var clientConnections = new List<ClientConnection>();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var clientSocket = await serverSocket.AcceptAsync(stoppingToken);

                var t = HandleNewClientConnectionAsync(clientSocket, stoppingToken);
                clientConnections.Add(new ClientConnection()
                {
                    HandlerTask = t
                });
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (SocketException e)
            {
                _logger.LogError(e, "An error occured");
            }
        }

        Task.WaitAll(clientConnections.Select(c => c.HandlerTask).ToArray(), stoppingToken);
        
        serverSocket.Close();
    }

    private async Task HandleNewClientConnectionAsync(Socket socket, CancellationToken stoppingToken)
    {
        var cancellationTokenSource = new CancellationTokenSource(3000);
        var requestReader = new DefaultRequestReader(_loggerFactory.CreateLogger<DefaultRequestReader>(), socket);
        // read request from socket
        var request = await requestReader.ReadRequestAsync(CancellationTokenSource
            .CreateLinkedTokenSource(stoppingToken, cancellationTokenSource.Token).Token);
        // create response
        // handle request
        // send back response
        await SendResponseAsync(socket);
        socket.Close();
    }
    
    private static async Task SendResponseAsync(Socket socket)
    {
        var stream = new NetworkStream(socket);
        var streamWriter = new StreamWriter(stream);

        await streamWriter.WriteLineAsync("HTTP/1.1 200 OK");
        await streamWriter.FlushAsync();
    }
}