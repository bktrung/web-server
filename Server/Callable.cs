using SDK;

namespace Server;

public class Callable : ICallable
{
    public required IMiddleware Middleware { get; set; }
    public ICallable? Next { get; set; }
    
    public async Task InvokeAsync(MiddlewareContext context, CancellationToken cancellationToken)
    {
        var next = Next ?? new NullCallable();
        await Middleware.InvokeAsync(context, next, cancellationToken);
    }
}