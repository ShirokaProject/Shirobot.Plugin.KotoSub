namespace Shirobot.Plugin.KotoSub.Features.Cards.Contracts;

/// <summary>A rendered card image and the file extension matching its encoded bytes.</summary>
internal sealed record RenderedCard(byte[] Bytes, string Extension)
{
    public string FileName => "kotosub-card" + Extension;
}
