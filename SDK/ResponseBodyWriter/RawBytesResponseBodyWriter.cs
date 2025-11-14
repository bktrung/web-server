namespace SDK;

public class RawBytesResponseBodyWriter : IResponseBodyWriter
{
    private readonly byte[] _bytes;

    public RawBytesResponseBodyWriter(byte[] bytes)
    {
        _bytes = bytes ?? Array.Empty<byte>();
    }

    public async Task WriteAsync(Stream bodyStream)
    {
        await bodyStream.WriteAsync(_bytes);
    }
}
