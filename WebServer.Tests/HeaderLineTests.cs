using FluentAssertions;
using Server;
using SDK;
using Xunit;

namespace WebServer.Tests;

public class HeaderLineTests
{
    [Fact]
    public void HeaderLine_TryParse_Should_Parse_Name_And_Value()
    {
        var ok = HeaderLine.TryParse("Host: example.com", out var header);
        ok.Should().BeTrue();
        header.Should().NotBeNull();
        header!.Name.Should().Be("Host");
        header.Values.ToString().Should().Be("example.com");
    }

    [Fact]
    public void HeaderLine_TryParse_Should_Fail_On_Invalid()
    {
        var ok = HeaderLine.TryParse("InvalidHeader", out var header);
        ok.Should().BeFalse();
        header.Should().BeNull();
    }
}
