using System.Text;
using SDK;

namespace Middleware.StaticContent;

public class StaticContentMiddleware : IMiddleware
{
    private readonly string _root;

    public StaticContentMiddleware(string? root = null)
    {
        var configured = string.IsNullOrWhiteSpace(root) ? "wwwroot" : root!;
        _root = ResolveRoot(configured);
    }

    private static string ResolveRoot(string configured)
    {
        // If the configured path is absolute and exists, use it as-is
        if (Path.IsPathRooted(configured) && Directory.Exists(configured))
            return Path.GetFullPath(configured);

        // Try CurrentDirectory first
        var fromCwd = TryResolveRelative(configured, Directory.GetCurrentDirectory());
        if (fromCwd is not null) return fromCwd;

        // Then try from AppContext.BaseDirectory (usually bin/Debug/netX.Y)
        var fromBase = TryResolveRelative(configured, AppContext.BaseDirectory);
        if (fromBase is not null) return fromBase;

        // As a last attempt, walk up a few levels starting from the base directory
        var fallback = WalkParentsFor(configured, AppContext.BaseDirectory, maxLevels: 6);
        if (fallback is not null) return fallback;

        // Give up — return the configured path as full path relative to current directory
        return Path.GetFullPath(configured);
    }

    private static string? TryResolveRelative(string relative, string start)
    {
        try
        {
            var combined = Path.GetFullPath(Path.Combine(start, relative));
            return Directory.Exists(combined) ? combined : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? WalkParentsFor(string relative, string start, int maxLevels)
    {
        try
        {
            var current = new DirectoryInfo(start);
            for (int i = 0; i < maxLevels && current is not null; i++)
            {
                var probe = Path.GetFullPath(Path.Combine(current.FullName, relative));
                if (Directory.Exists(probe)) return probe;
                current = current.Parent;
            }
        }
        catch
        {
            // ignore and return null
        }
        return null;
    }

    private static string MapContentType(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".html" or ".htm" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "application/javascript; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".txt" => "text/plain; charset=utf-8",
            _ => "application/octet-stream"
        };
    }

    public async Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken)
    {
        if (context.Request.Method == WMethod.Get)
        {
            var url = context.Request.Url;
            if (string.IsNullOrEmpty(url))
            {
                await next.InvokeAsync(context, cancellationToken);
                return;
            }

            if (url == "/") url = "/index.html"; // default document

            // prevent path traversal
            var sanitized = url.Replace('\\', '/');
            if (sanitized.StartsWith('/')) sanitized = sanitized[1..];
            var combined = Path.GetFullPath(Path.Combine(_root, sanitized));
            var rootFull = Path.GetFullPath(_root);
            if (!combined.StartsWith(rootFull, StringComparison.Ordinal))
            {
                await next.InvokeAsync(context, cancellationToken);
                return;
            }

            var file = new FileInfo(combined);
            if (file.Exists)
            {
                // For text, read as string; for others, read bytes
                var contentType = MapContentType(file.FullName);
                if (contentType.StartsWith("text/") || contentType.Contains("json") || contentType.Contains("javascript") || contentType.Contains("xml"))
                {
                    var fileContent = await File.ReadAllTextAsync(file.FullName, Encoding.UTF8, cancellationToken);
                    var byteCount = Encoding.UTF8.GetByteCount(fileContent);
                    context.Response.ContentType = contentType;
                    context.Response.ContentLength = byteCount;
                    context.Response.ResponseBodyWriter = new StringResponseBodyWriter(fileContent);
                }
                else
                {
                    var bytes = await File.ReadAllBytesAsync(file.FullName, cancellationToken);
                    context.Response.ContentType = contentType;
                    context.Response.ContentLength = bytes.Length;
                    context.Response.ResponseBodyWriter = new RawBytesResponseBodyWriter(bytes);
                }
                context.Response.StatusCode = HttpResponseCode.Ok;

                return;
            }
        }

        await next.InvokeAsync(context, cancellationToken);
    }
}