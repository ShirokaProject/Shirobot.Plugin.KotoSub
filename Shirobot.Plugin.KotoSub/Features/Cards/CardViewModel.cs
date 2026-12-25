using System.Globalization;
using Avalonia.Media.Imaging;

namespace Shirobot.Plugin.KotoSub.Features.Cards;

internal sealed class CardViewModel : IDisposable
{
    public string SourceName { get; init; } = string.Empty;
    public string PlatformInitial => Initial(SourceName);
    public string SitePlatformName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);
    public string FeedName { get; init; } = string.Empty;
    public string AuthorName { get; init; } = string.Empty;
    public bool HasAuthor => !string.IsNullOrWhiteSpace(AuthorName);
    public string AuthorInitial => Initial(AuthorName);
    public string PublishedText { get; init; } = string.Empty;
    public bool HasPublishedText => !string.IsNullOrWhiteSpace(PublishedText);
    public string PublishedDateText { get; init; } = string.Empty;
    public bool HasPublishedDate => !string.IsNullOrWhiteSpace(PublishedDateText);
    public string Link { get; init; } = string.Empty;
    public string TagsText { get; init; } = string.Empty;
    public bool HasTags => !string.IsNullOrWhiteSpace(TagsText);
    public string DurationText { get; init; } = string.Empty;
    public bool HasDuration => !string.IsNullOrWhiteSpace(DurationText);
    public string ViewCountText { get; init; } = string.Empty;
    public bool HasViewCount => !string.IsNullOrWhiteSpace(ViewCountText);
    public string DanmakuCountText { get; init; } = string.Empty;
    public string LikeCountText { get; init; } = string.Empty;
    public bool HasLikeCount => !string.IsNullOrWhiteSpace(LikeCountText);
    public string CoinCountText { get; init; } = string.Empty;
    public bool HasCoinCount => !string.IsNullOrWhiteSpace(CoinCountText);
    public string FavoriteCountText { get; init; } = string.Empty;
    public bool HasFavoriteCount => !string.IsNullOrWhiteSpace(FavoriteCountText);
    public string ShareCountText { get; init; } = string.Empty;
    public bool HasShareCount => !string.IsNullOrWhiteSpace(ShareCountText);
    public string CategoryText { get; init; } = string.Empty;
    public bool HasCategory => !string.IsNullOrWhiteSpace(CategoryText);
    public bool HasVideoStats => !string.IsNullOrWhiteSpace(ViewCountText) ||
                                 !string.IsNullOrWhiteSpace(LikeCountText) ||
                                 !string.IsNullOrWhiteSpace(CoinCountText) ||
                                 !string.IsNullOrWhiteSpace(FavoriteCountText) ||
                                 !string.IsNullOrWhiteSpace(ShareCountText);
    public string ViewCountLabel => $"{ViewCountText} 播放";
    public string LikeCountLabel => $"{LikeCountText} 点赞";
    public string CoinCountLabel => $"{CoinCountText} 投币";
    public string FavoriteCountLabel => $"{FavoriteCountText} 收藏";
    public string ShareCountLabel => $"{ShareCountText} 转发";
    public string GitEventTypeText { get; init; } = string.Empty;
    public bool HasGitEventType => !string.IsNullOrWhiteSpace(GitEventTypeText);
    public string GitStatusText { get; init; } = string.Empty;
    public bool HasGitStatus => !string.IsNullOrWhiteSpace(GitStatusText);
    public string GitRepositoryText { get; init; } = string.Empty;
    public bool HasGitRepository => !string.IsNullOrWhiteSpace(GitRepositoryText);
    public bool NoGitRepository => !HasGitRepository;
    public string GitReferenceText { get; init; } = string.Empty;
    public bool HasGitReference => !string.IsNullOrWhiteSpace(GitReferenceText);
    public Bitmap? Avatar { get; init; }
    public bool HasAvatar => Avatar is not null;
    public Bitmap? Cover { get; init; }
    public bool HasCover => Cover is not null;
    public bool NoCover => !HasCover;

    private static string Initial(string text) =>
        string.IsNullOrWhiteSpace(text) ? "?" : StringInfo.GetNextTextElement(text.Trim()).ToUpperInvariant();

    public void Dispose()
    {
        Avatar?.Dispose();
        Cover?.Dispose();
    }
}
