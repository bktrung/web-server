using System.Text;

namespace SDK;

public class StringResponseBodyWriter : IResponseBodyWriter
{
    private readonly byte[] _contentBytes;
    
    public StringResponseBodyWriter(string content)
    {
        _contentBytes = Encoding.UTF8.GetBytes(content);
    }
    
    public async Task WriteAsync(Stream bodyStream)
    {
        await bodyStream.WriteAsync(_contentBytes);
    }
}