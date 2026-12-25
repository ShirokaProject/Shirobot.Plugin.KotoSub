using ShiroBot.AvaloniaSdk;
using ShiroBot.SDK.Plugin;

namespace Shirobot.Plugin.KotoSub.Features.Cards;

/// <summary>Shared card render dimensions, matching MyParser's 1.5x high-resolution output.</summary>
internal static class CardRenderSettings
{
    public static double Dpi => ControlRenderOptions.Default.Dpi * 1.5;

    public static ControlRenderOptions Options => new(RenderTheme.Auto, Dpi);
}
