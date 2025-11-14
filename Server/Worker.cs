using System.Net;
using System.Net.Sockets;
using System.Text;
using Middleware.StaticContent;
using SDK;
using Server.DefaultMiddlewares;
using Server.RequestReader;

namespace Server;

public class Worker : BackgroundService
{
    private readonly WebServerOptions _options;
    private readonly IRequestReaderFactory _requestReaderFactory;
    private readonly IResponseWriterFactory _responseWriterFactory;
    private readonly ILogger<Worker> _logger;

    private ICallable _firstMiddlewares = new NullCallable();

    public Worker(WebServerOptions options, IRequestReaderFactory requestReaderFactory,
        IResponseWriterFactory responseWriterFactory, ILogger<Worker> logger, ILoggerFactory loggerFactory)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _requestReaderFactory = requestReaderFactory;
        _responseWriterFactory = responseWriterFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Register middlewares in reverse order (last added runs last)
        AddMiddlewares(new NotFoundMiddleware());
        AddMiddlewares(new StaticContentMiddleware(_options.WebRoot));
        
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

        try
        {
            await Task.WhenAll(clientConnections.Select(c => c.HandlerTask));
        }
        catch (OperationCanceledException)
        {
            // ignore during shutdown
        }
        
        serverSocket.Close();
    }

    private async Task HandleNewClientConnectionAsync(Socket socket, CancellationToken stoppingToken)
    {
        try
        {
            using var readTimeoutCts = new CancellationTokenSource(3000);
            var requestReader = _requestReaderFactory.Create(socket);

            // read request from socket
            var linkedReadCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, readTimeoutCts.Token);
            var request = await requestReader.ReadRequestAsync(linkedReadCts.Token);

            // create response
            var response = new WResponse();

            // handle request
            using var invokeTimeoutCts = new CancellationTokenSource(15000);
            var linkedInvokeCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, invokeTimeoutCts.Token);
            await InvokeMiddlewaresAsync(new MiddlewareContext { Request = request, Response = response }, linkedInvokeCts.Token);

            // send back response
            var responseWriter = _responseWriterFactory.Create(socket);
            await responseWriter.SendResponseAsync(response);
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Request handling canceled (timeout or shutdown)");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while handling client connection");
            try
            {
                var responseWriter = _responseWriterFactory.Create(socket);
                var err = new WResponse
                {
                    StatusCode = HttpResponseCode.BadRequest,
                    ContentLength = 0,
                    ContentType = "text/plain"
                };
                await responseWriter.SendResponseAsync(err);
            }
            catch
            {
                // ignore secondary failures
            }
        }
        finally
        {
            try { socket.Shutdown(SocketShutdown.Both); } catch { /* ignore */ }
            try { socket.Close(); } catch { /* ignore */ }
        }
    }

    private async Task InvokeMiddlewaresAsync(MiddlewareContext context, CancellationToken cancellationToken)
    {
        await _firstMiddlewares.InvokeAsync(context, cancellationToken);
    }

    private void AddMiddlewares(IMiddleware middleware)
    {
        _firstMiddlewares = new Callable() { Middleware = middleware, Next = _firstMiddlewares};
    }
}