using System.Net;

namespace Shirobot.Plugin.KotoSub;

/// <summary>Builds the plugin's HTTP clients from the optional proxy setting.</summary>
internal static class ProxyHttpClientFactory
{
    private static readonly string[] ProxySchemes = ["http", "https", "socks4", "socks4a", "socks5", "socks5h"];

    /// <summary>Validates a proxy address; empty means use the system or environment default.</summary>
    public static bool TryValidate(string? value, out string normalized)
    {
        normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0) return true;

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) ||
            !ProxySchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(uri.Host) ||
            uri.AbsolutePath is not ("" or "/") ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            return false;

        return true;
    }

    public static HttpClient CreateClient(string? proxyUrl, bool allowAutoRedirect) =>
        new(CreateHandler(proxyUrl, allowAutoRedirect)) { Timeout = Timeout.InfiniteTimeSpan };

    public static HttpClientHandler CreateHandler(string? proxyUrl, bool allowAutoRedirect)
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = allowAutoRedirect };
        if (!TryValidate(proxyUrl, out var normalized) || normalized.Length == 0) return handler;

        var uri = new Uri(normalized);
        var builder = new UriBuilder(uri) { UserName = string.Empty, Password = string.Empty };
        var proxy = new WebProxy(builder.Uri);
        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var credentials = uri.UserInfo.Split(':', 2);
            proxy.Credentials = new NetworkCredential(
                Uri.UnescapeDataString(credentials[0]),
                credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : string.Empty);
        }

        handler.UseProxy = true;
        handler.Proxy = proxy;
        return handler;
    }
}
