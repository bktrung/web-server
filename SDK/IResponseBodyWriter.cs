namespace SDK;

public interface IResponseBodyWriter
{
    Task WriteAsync(Stream bodyStream);
}