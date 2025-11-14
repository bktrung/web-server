using System.Net;

namespace Server;

public class WebServerOptions
{
    public string IPAddress { get; init; } = string.Empty;
    public int Port { get; init; } = 80;
    public string WebRoot { get; init; } = "wwwroot";
}