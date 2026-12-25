using System.Net;
using Xunit;

namespace Shirobot.Plugin.KotoSub.Tests;

public sealed class ProxyHttpClientFactoryTests
{
    [Theory]
    [InlineData("http://127.0.0.1:7890")]
    [InlineData(" https://proxy.example:8443 ")]
    [InlineData("socks5://127.0.0.1:1080")]
    [InlineData("socks5h://user:pass@127.0.0.1:1080")]
    [InlineData("")]
    public void AcceptsSupportedProxyAddresses(string value)
    {
        Assert.True(ProxyHttpClientFactory.TryValidate(value, out var normalized));
        Assert.Equal(value.Trim(), normalized);
    }

    [Theory]
    [InlineData("127.0.0.1:7890")]
    [InlineData("ftp://127.0.0.1:21")]
    [InlineData("http://")]
    [InlineData("http://127.0.0.1:7890/path")]
    public void RejectsInvalidProxyAddresses(string value) =>
        Assert.False(ProxyHttpClientFactory.TryValidate(value, out _));

    [Fact]
    public void ConfiguredProxyIsUsedForRequests()
    {
        using var handler = ProxyHttpClientFactory.CreateHandler("http://user:secret@127.0.0.1:7890", false);

        Assert.True(handler.UseProxy);
        var proxy = Assert.IsType<WebProxy>(handler.Proxy);
        Assert.Equal(new Uri("http://127.0.0.1:7890/"), proxy.Address);
        var credentials = Assert.IsType<NetworkCredential>(proxy.Credentials);
        Assert.Equal("user", credentials.UserName);
        Assert.Equal("secret", credentials.Password);
        Assert.Equal(new Uri("http://127.0.0.1:7890/"),
            handler.Proxy.GetProxy(new Uri("https://github.com/Tryanks/tcode/releases.atom")));
    }

    [Fact]
    public void EmptyProxyKeepsHandlerDefault()
    {
        using var handler = ProxyHttpClientFactory.CreateHandler("", false);

        Assert.Null(handler.Proxy);
        Assert.False(handler.AllowAutoRedirect);
    }
}
