using System.Net.Sockets;
using SDK;
using Server.ResponseWriter;

namespace Server;

public class ResponseWriterFactory : IResponseWriterFactory
{
    private readonly ILoggerFactory _loggerFactory;
    
    public ResponseWriterFactory(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }
    
    public IResponseWriter Create(Socket socket)
    {
        return new DefaultResponseWriter(_loggerFactory.CreateLogger<DefaultResponseWriter>(), socket);
    }
}