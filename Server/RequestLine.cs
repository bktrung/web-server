using SDK;

namespace Server;

public class RequestLine
{
    public WMethod Method { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
}