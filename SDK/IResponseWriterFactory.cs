using System.Net.Sockets;

namespace SDK;

public interface IResponseWriterFactory
{
    IResponseWriter Create(Socket socket);
}