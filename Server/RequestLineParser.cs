using SDK;

namespace Server;

public class RequestLineParser
{
    public static bool TryParse(string line, out RequestLine? requestLine)
    {
        ArgumentNullException.ThrowIfNull(line);
        requestLine = null;

        if (!line.StartsWith("GET ")) return false;
        var idx = line.IndexOf(' ', 4);
        if (idx == -1) return false;
        requestLine = new RequestLine
        {
            Method = WMethod.Get,
            Url = line[4..idx],
            Version = line[(idx + 1)..]
        };

        return true;
    }
}