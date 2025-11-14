using System.Net.Sockets;

namespace SDK;

public interface IRequestReaderFactory
{
    IRequestReader Create(Socket socket);
}