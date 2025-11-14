using SDK;

namespace Server.DefaultMiddlewares;

public class NullMiddleware : IMiddleware
{
    public Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}