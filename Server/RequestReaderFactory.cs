using System.Net.Sockets;
using SDK;
using Server.RequestReader;

namespace Server;

public class RequestReaderFactory : IRequestReaderFactory
{
    private readonly ILoggerFactory _loggerFactory;

    public RequestReaderFactory(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }
    
    public IRequestReader Create(Socket socket)
    {
        return new DefaultRequestReader(_loggerFactory.CreateLogger<DefaultRequestReader>(), socket);
    }
}