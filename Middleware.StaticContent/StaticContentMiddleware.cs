using System.Text;
using SDK;

namespace Middleware.StaticContent;

public class StaticContentMiddleware : IMiddleware
{
    private readonly string _root = "/home/toz/Public/Projects/dotnet/WebServer/wwwroot";

    public async Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken)
    {
        if (context.Request.Method == WMethod.Get)
        {
            var url = context.Request.Url;
            if (url.StartsWith("/")) url = url.Substring(1);

            var filePath = Path.Combine(_root, url);
            var file = new FileInfo(filePath);
            if (file.Exists)
            {
                var fileContent = await File.ReadAllTextAsync(file.FullName, cancellationToken);
            
                var byteCount = Encoding.UTF8.GetByteCount(fileContent);

                context.Response.ContentType = "text/html";
                context.Response.ContentLength = byteCount;
                context.Response.ResponseBodyWriter = new StringResponseBodyWriter(fileContent);
                context.Response.StatusCode = HttpResponseCode.Ok;

                return;
            }
        }

        await next.InvokeAsync(context, cancellationToken);
    }
}