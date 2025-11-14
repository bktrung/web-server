using SDK;

namespace Server.DefaultMiddlewares;

public class NotFoundMiddleware : IMiddleware
{
    private static readonly IResponseBodyWriter EmptyBodyContentWriter = new StringResponseBodyWriter("");
    
    public Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken)
    {
        context.Response.ContentLength = 0;
        context.Response.StatusCode = HttpResponseCode.NotFound;
        context.Response.ContentType = "text/html";
        context.Response.ResponseBodyWriter = EmptyBodyContentWriter;
        
        return Task.CompletedTask;
    }
}