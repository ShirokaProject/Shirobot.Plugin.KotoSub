using System.Net;
using System.Net.Http.Headers;
using Xunit;

namespace Shirobot.Plugin.KotoSub.Tests;

public sealed class OnDemandFetchTests
{
    [Fact]
    public async Task ManualFetchDoesNotSendStoredValidators()
    {
        string? sentIfNoneMatch = null;
        DateTimeOffset? sentIfModifiedSince = null;
        using var http = new HttpClient(new Handler(request =>
        {
            sentIfNoneMatch = request.Headers.IfNoneMatch.SingleOrDefault()?.ToString();
            sentIfModifiedSince = request.Headers.IfModifiedSince;
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    "<rss><channel><item><guid>one</guid><title>One</title><link>https://example.test/one</link></item></channel></rss>")
            };
            response.Headers.ETag = new EntityTagHeaderValue("\"new\"");
            return response;
        }));
        var config = new KotoSubConfig { AllowPrivateUrls = true };
        var feeds = new TargetRegistry();
        feeds.LoadFrom(new Dictionary<string, PersistentTarget>
        {
            ["feed"] = new()
            {
                Key = "https://example.test/feed",
                ProviderId = "rss",
                ETag = "\"old\"",
                LastModified = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)
            }
        });
        var progress = new TargetProgress(feeds);
        var sources = DefaultSources.Create(new RssFetcher(() => http, () => config));
        var fetch = new OnDemandFetch(feeds, progress, sources);

        var result = await fetch.FetchFeedAsync("feed", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result!.Items);
        Assert.Null(sentIfNoneMatch);
        Assert.Null(sentIfModifiedSince);
        Assert.True(feeds.TryGet("feed", out var feed));
        Assert.Equal("\"new\"", feed.ETag);
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
