using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Middleware.StaticContent;
using SDK;
using Xunit;

namespace WebServer.Tests;

public class StaticContentMiddlewareTests
{
    private sealed class CaptureMiddleware : IMiddleware
    {
        public bool WasCalled { get; private set; }
        public Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken)
        {
            WasCalled = true;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Should_Serve_IndexHtml_From_Root()
    {
        using var dir = new TempDir();
        var indexPath = Path.Combine(dir.Path, "index.html");
        var html = "<html><body>Hello</body></html>";
        await File.WriteAllTextAsync(indexPath, html, Encoding.UTF8);

        var mw = new StaticContentMiddleware(dir.Path);
        var context = new MiddlewareContext
        {
            Request = new WRequest
            {
                Method = WMethod.Get,
                Url = "/",
                HttpVersion = "HTTP/1.1",
                Host = "localhost",
                Headers = new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>()
            },
            Response = new WResponse()
        };
        var next = new Server.NullCallable();

        await mw.InvokeAsync(context, next, CancellationToken.None);

        context.Response.StatusCode.Should().Be(HttpResponseCode.Ok);
        context.Response.ContentType.Should().StartWith("text/html");
        context.Response.ContentLength.Should().Be(Encoding.UTF8.GetByteCount(html));
    }

    [Fact]
    public async Task Should_Call_Next_When_File_Missing()
    {
        using var dir = new TempDir();
        var mw = new StaticContentMiddleware(dir.Path);
        var context = new MiddlewareContext
        {
            Request = new WRequest
            {
                Method = WMethod.Get,
                Url = "/nope.html",
                HttpVersion = "HTTP/1.1",
                Host = "localhost",
                Headers = new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>()
            },
            Response = new WResponse()
        };
        var capture = new CaptureMiddleware();
        var callable = new Server.Callable { Middleware = capture, Next = new Server.NullCallable() };

        await mw.InvokeAsync(context, callable, CancellationToken.None);

        capture.WasCalled.Should().BeTrue();
    }
}

internal sealed class TempDir : IDisposable
{
    public string Path { get; }
    public TempDir()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
        Directory.CreateDirectory(Path);
    }
    public void Dispose()
    {
        try { Directory.Delete(Path, true); } catch { /* ignore */ }
    }
}
