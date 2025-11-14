namespace SDK;

public interface ICallable
{
    public Task InvokeAsync(MiddlewareContext context, CancellationToken cancellationToken);    
}