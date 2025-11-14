namespace SDK;

public class NullResponseBodyWriter : IResponseBodyWriter
{
    public Task WriteAsync(Stream bodyStream)
    {
        return Task.CompletedTask;
    }
    
    public static readonly NullResponseBodyWriter Instance = new();
}