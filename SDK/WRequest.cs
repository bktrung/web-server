using System.Net.Http.Headers;
using Microsoft.Extensions.Primitives;

namespace SDK;

public class WRequest
{
    public required WMethod Method { get; set; }
    public required string Url { get; set; }
    public required string HttpVersion { get; set; }
    public required string Host { get; set; }
    public bool IsKeepAlive { get; set; } = false;
    public required IDictionary<string, StringValues> Headers { get; set; }
}