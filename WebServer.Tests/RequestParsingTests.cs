using FluentAssertions;
using Server;
using Xunit;

namespace WebServer.Tests;

public class RequestParsingTests
{
    [Theory]
    [InlineData("GET / HTTP/1.1", "/", "HTTP/1.1")]
    [InlineData("GET /index.html HTTP/1.1", "/index.html", "HTTP/1.1")]
    public void RequestLineParser_Should_Parse_Get(string line, string url, string version)
    {
        var ok = RequestLineParser.TryParse(line, out var req);
        ok.Should().BeTrue();
        req.Should().NotBeNull();
        req!.Url.Should().Be(url);
        req.Version.Should().Be(version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("POST / HTTP/1.1")]
    [InlineData("GET /")]
    public void RequestLineParser_Should_Reject_Invalid(string line)
    {
        var ok = RequestLineParser.TryParse(line, out var req);
        ok.Should().BeFalse();
        req.Should().BeNull();
    }
}
