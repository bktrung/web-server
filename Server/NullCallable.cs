using SDK;

namespace Server;

public class NullCallable : ICallable
{
    public Task InvokeAsync(MiddlewareContext context, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}