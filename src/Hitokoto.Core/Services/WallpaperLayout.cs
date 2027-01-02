using System.Text;
using Hitokoto.Core.Models;

namespace Hitokoto.Core.Services;

/// <summary>
/// Framework-independent geometry and copy for the hitokoto.cn welcome poster.
/// Values mirror the live page's CSS (app-4bMNBmzE.css, data-v-ab80dab3):
/// .welcome-bg brightness(.55), .hitokoto-hero width:55%,
/// .hitokoto-text 2.3rem / 50px, .hitokoto-author #fffc / 20px / margin-top 40px,
/// .bracket 30px 『』, .welcome-footer 13px bottom 5px right 15px.
/// </summary>
public sealed record WallpaperHero(
    double Scale,
    double HeroX,
    double HeroWidth,
    double SentenceFontSize,
    double LineHeight,
    double AuthorFontSize,
    double AuthorGap,
    double BracketFontSize,
    double SentencePaddingX,
    double SentencePaddingY,
    double FooterFontSize,
    double FooterRight,
    double FooterBottom);

public static class WallpaperLayout
{
    public const string LeftBracket = "『";
    public const string RightBracket = "』";
    public const string FooterText =
        "Sponsored by Dogecloud. © 2016-2026 MoeTeam. All Rights Reserved. 沪ICP备16031287号-1. 交流讨论";

    public const double BaseWidth = 1920;
    public const double BaseHeight = 1080;
    public const double Brightness = 0.55;
    public const double HeroWidthRatio = 0.55;
    public const double SentenceBaseSize = 2.3 * 16;
    public const double SentenceBaseLineHeight = 50;
    public const double AuthorBaseSize = 20;
    public const double AuthorBaseGap = 40;
    public const double BracketBaseSize = 30;
    public const double FooterBaseSize = 13;
    public const double FooterBaseRight = 15;
    public const double FooterBaseBottom = 5;
    public const double SentenceBasePaddingX = 50;
    public const double SentenceBasePaddingY = 15;

    /// <summary>Uniform scale relative to the 1920x1080 reference layout.</summary>
    public static double ScaleFor(int width, int height) =>
        Math.Clamp(Math.Min(width / BaseWidth, height / BaseHeight), 0.45, 3.0);

    public static WallpaperHero Compute(int width, int height)
    {
        width = Math.Max(320, width);
        height = Math.Max(240, height);
        var scale = ScaleFor(width, height);
        var heroWidth = Math.Min(width * 0.92, Math.Max(420 * scale, width * HeroWidthRatio));
        return new WallpaperHero(
            Scale: scale,
            HeroX: (width - heroWidth) / 2,
            HeroWidth: heroWidth,
            SentenceFontSize: SentenceBaseSize * scale,
            LineHeight: SentenceBaseLineHeight * scale,
            AuthorFontSize: AuthorBaseSize * scale,
            AuthorGap: AuthorBaseGap * scale,
            BracketFontSize: BracketBaseSize * scale,
            SentencePaddingX: SentenceBasePaddingX * scale,
            SentencePaddingY: SentenceBasePaddingY * scale,
            FooterFontSize: FooterBaseSize * scale,
            FooterRight: FooterBaseRight * scale,
            FooterBottom: FooterBaseBottom * scale);
    }

    /// <summary>Author line matching the live welcome page: " —— 作者「作品」".</summary>
    public static string AuthorLine(Sentence sentence)
    {
        var source = sentence.DisplaySource;
        return string.IsNullOrWhiteSpace(source) ? string.Empty : $" —— {source}";
    }

    /// <summary>
    /// Shrink the sentence font (and line height) when a long quote would exceed
    /// 72% of the screen height, keeping the author line and footer visible.
    /// </summary>
    public static double FitSentenceFontSize(WallpaperHero hero, int lineCount, int height)
    {
        var lines = Math.Max(1, lineCount);
        var available = height * 0.72 - hero.AuthorGap - hero.AuthorFontSize - 2 * hero.SentencePaddingY;
        var currentLineHeight = hero.LineHeight;
        if (lines * currentLineHeight <= available)
        {
            return hero.SentenceFontSize;
        }
        var factor = Math.Clamp(available / (lines * currentLineHeight), 0.42, 1.0);
        return hero.SentenceFontSize * factor;
    }

    /// <summary>
    /// Greedy rune-aware wrapping. <paramref name="measure"/> returns the pixel
    /// width of a candidate line; maxWidth is the usable width inside the hero.
    /// </summary>
    public static List<string> WrapText(string text, double maxWidth, Func<string, double> measure)
    {
        var result = new List<string>();
        maxWidth = Math.Max(1, maxWidth);
        var current = new StringBuilder();

        void Flush()
        {
            if (current.Length > 0)
            {
                result.Add(current.ToString());
                current.Clear();
            }
        }

        foreach (var rune in (text ?? string.Empty).EnumerateRunes())
        {
            if (rune.Value == '\n')
            {
                Flush();
                continue;
            }
            if (rune.Value == '\r')
            {
                continue;
            }
            var piece = rune.ToString();
            var candidate = current.ToString() + piece;
            if (current.Length > 0 && measure(candidate) > maxWidth)
            {
                Flush();
                current.Append(piece);
            }
            else
            {
                current.Append(piece);
            }
        }
        Flush();
        return result.Count > 0 ? result : [""];
    }
}
