namespace SDK;

public interface IMiddleware
{
    public Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken);
}