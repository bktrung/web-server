using System.Net.Sockets;

namespace SDK;

public interface IResponseWriter
{
    Task SendResponseAsync(WResponse response);
}