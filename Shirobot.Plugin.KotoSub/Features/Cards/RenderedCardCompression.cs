using ShiroBot.SDK.Plugin;
using SkiaSharp;

namespace Shirobot.Plugin.KotoSub.Features.Cards;

/// <summary>Re-encodes large rendered PNGs as JPEG/WebP to keep uploads fast on chat platforms.</summary>
internal static class RenderedCardCompression
{
    private const int MinimumBytes = 128 * 1024;
    private const long MaximumPixels = 64_000_000;
    private static readonly SemaphoreSlim Slots = new(2);

    public static async Task<RenderedCard> TryCompressAsync(byte[] png, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (png.Length < MinimumBytes) return new RenderedCard(png, ".png");

        await Slots.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => Compress(png, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            BotLog.Warning($"[KotoSub] 卡片压缩失败，保留 PNG: {ex.GetType().Name}: {ex.Message}");
            return new RenderedCard(png, ".png");
        }
        finally
        {
            Slots.Release();
        }
    }

    private static RenderedCard Compress(byte[] png, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var stream = new MemoryStream(png, writable: false);
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.FrameCount > 1 ||
            (long)codec.Info.Width * codec.Info.Height > MaximumPixels)
            return new RenderedCard(png, ".png");

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null) return new RenderedCard(png, ".png");
        bitmap.SetImmutable();
        using var pixels = bitmap.PeekPixels();
        if (pixels is null) return new RenderedCard(png, ".png");
        var opaque = pixels.ComputeIsOpaque();
        cancellationToken.ThrowIfCancellationRequested();
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(opaque ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Webp, 88);
        if (encoded is not null && encoded.Size < png.Length && !cancellationToken.IsCancellationRequested)
            return new RenderedCard(encoded.ToArray(), opaque ? ".jpg" : ".webp");
        cancellationToken.ThrowIfCancellationRequested();
        return new RenderedCard(png, ".png");
    }
}
