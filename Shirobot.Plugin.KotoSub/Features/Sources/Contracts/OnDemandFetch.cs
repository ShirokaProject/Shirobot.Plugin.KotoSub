using System.Diagnostics;

namespace Shirobot.Plugin.KotoSub.Features.Sources.Contracts;

/// <summary>Fetches on request (adding a subscription, "latest", "test") outside the polling schedule.</summary>
internal sealed class OnDemandFetch(TargetRegistry feeds, TargetProgress progress, SourceCatalog sources)
{
    public Task<SourceUpdateBatch> FetchNewAsync(ISubscriptionSource source, string url, CancellationToken cancellationToken) =>
        source.FetchAsync(new FetchRequest(url), cancellationToken);

    /// <summary>Fetches a known feed; null when it is unknown or the fetch failed.</summary>
    public async Task<SourceUpdateBatch?> FetchFeedAsync(string feedId, CancellationToken cancellationToken)
    {
        if (!feeds.TryGet(feedId, out var feed)) return null;

        var elapsed = Stopwatch.StartNew();
        try
        {
            // Manual commands always need the entry list, so they must not send validators: a 304 would
            // leave the reply with nothing to show even though the feed is reachable.
            var result = await sources.ForTarget(feed).FetchAsync(
                new FetchRequest(feed.Key, null, null, feed.ProviderState), cancellationToken);
            progress.ApplyMetadata(feedId, result);
            progress.SetValidators(feedId, result.ETag, result.LastModified);
            BotLog.Info($"[KotoSub] 手动抓取成功 feed={feedId} host={FeedUrl.HostOf(feed.Key)} " +
                        $"items={result.Items.Count} elapsed_ms={elapsed.ElapsedMilliseconds}");
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            BotLog.Warning($"[KotoSub] 手动抓取失败 feed={feedId} host={FeedUrl.HostOf(feed.Key)} " +
                           $"elapsed_ms={elapsed.ElapsedMilliseconds} error={FetchLog.Describe(ex)}");
            return null;
        }
    }
}
