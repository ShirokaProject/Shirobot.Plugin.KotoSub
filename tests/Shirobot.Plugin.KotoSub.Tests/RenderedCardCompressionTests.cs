using SkiaSharp;
using Xunit;

namespace Shirobot.Plugin.KotoSub.Tests;

public sealed class RenderedCardCompressionTests
{
    [Fact]
    public async Task SmallPngIsKeptAsPng()
    {
        var png = EncodePng(24, 24, opaque: true);

        var result = await RenderedCardCompression.TryCompressAsync(png, CancellationToken.None);

        Assert.Equal(".png", result.Extension);
        Assert.Equal(png, result.Bytes);
        Assert.Equal("kotosub-card.png", result.FileName);
    }

    [Fact]
    public async Task LargeOpaquePngIsCompressedToJpeg()
    {
        var png = EncodePng(420, 420, opaque: true);
        Assert.True(png.Length >= 128 * 1024);

        var result = await RenderedCardCompression.TryCompressAsync(png, CancellationToken.None);

        Assert.Equal(".jpg", result.Extension);
        Assert.Equal("kotosub-card.jpg", result.FileName);
        Assert.True(result.Bytes.Length < png.Length);
        using var stream = new MemoryStream(result.Bytes, writable: false);
        using var codec = SKCodec.Create(stream);
        Assert.NotNull(codec);
        Assert.Equal(420, codec.Info.Width);
        Assert.Equal(420, codec.Info.Height);
    }

    [Fact]
    public async Task LargeTransparentPngIsCompressedToWebp()
    {
        var png = EncodePng(420, 420, opaque: false);
        Assert.True(png.Length >= 128 * 1024);

        var result = await RenderedCardCompression.TryCompressAsync(png, CancellationToken.None);

        Assert.Equal(".webp", result.Extension);
        Assert.Equal("kotosub-card.webp", result.FileName);
        Assert.True(result.Bytes.Length < png.Length);
    }

    private static byte[] EncodePng(int width, int height, bool opaque)
    {
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var random = new Random(12345);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var alpha = opaque ? (byte)255 : (byte)random.Next(40, 255);
            bitmap.SetPixel(x, y, new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), alpha));
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
