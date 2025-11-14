using SDK;

namespace Server;

public class Callable : ICallable
{
    public required IMiddleware Middleware { get; set; }
    public ICallable? Next { get; set; }
    
    public async Task InvokeAsync(MiddlewareContext context, CancellationToken cancellationToken)
    {
        if (Next == null) throw new InvalidOperationException("Next middleware is not set");
        Console.WriteLine("Calling to middleware");
        await Middleware.InvokeAsync(context, Next, cancellationToken);
    }
}