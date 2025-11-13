using SDK;

namespace Server;

public class HeaderLine
{
    public static bool TryParse(string? headerLine, out WHeader? header)
    {
        ArgumentNullException.ThrowIfNull(headerLine, nameof(headerLine));

        var idx = headerLine.IndexOf(':');
        if (idx < 0)
        {
            header = null;
            return false;
        }

        header = new WHeader()
        {
            Name = headerLine[..idx].Trim(),
            Values = headerLine[(idx + 1)..].Trim()
        };
        
        return true;
    }
}