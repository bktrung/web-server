using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using SDK;
using Server;
using Xunit;

namespace WebServer.Tests;

public class CallableChainTests
{
    private sealed class OrderMiddleware : IMiddleware
    {
        private readonly int _id;
        private readonly List<int> _calls;
        public OrderMiddleware(int id, List<int> calls)
        {
            _id = id; _calls = calls;
        }
        public Task InvokeAsync(MiddlewareContext context, ICallable next, CancellationToken cancellationToken)
        {
            _calls.Add(_id);
            return next.InvokeAsync(context, cancellationToken);
        }
    }

    [Fact]
    public async Task Should_Invoke_Middlewares_In_Registered_Order()
    {
        var calls = new List<int>();
        var first = new Callable { Middleware = new OrderMiddleware(1, calls) };
        var second = new Callable { Middleware = new OrderMiddleware(2, calls) };
        first.Next = second;
        // Second.Next intentionally left null to test NullCallable defaulting

        var ctx = new MiddlewareContext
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

        await first.InvokeAsync(ctx, CancellationToken.None);

        calls.Should().ContainInOrder(1, 2);
    }
}
