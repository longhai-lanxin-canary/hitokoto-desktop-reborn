using Hitokoto.Core.Models;
using Hitokoto.Core.Services;
using SkiaSharp;

namespace Hitokoto.App.Platform;

/// <summary>
/// Renders a 1:1 reproduction of the hitokoto.cn welcome poster to a PNG sized
/// to the primary display: dimmed official background, 『』 brackets, centered
/// sentence, right-aligned " —— 作者「作品」", and the bottom-right footer.
/// Interactive buttons (like / share / drawer) are intentionally excluded.
/// </summary>
public sealed class WallpaperRenderer(string? outputDirectory = null)
{
    private static readonly string[] FallbackFamilies =
    [
        "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC",
        "Noto Sans CJK SC", "Noto Sans SC", "WenQuanYi Micro Hei",
        "Hiragino Sans GB", "Arial Unicode MS"
    ];

    private readonly string _directory = outputDirectory ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HitokotoDesktop", "wallpapers");

    public string Render(Sentence sentence, string? backgroundPath, string? preferredFont, int width, int height)
    {
        width = Math.Max(320, width);
        height = Math.Max(240, height);
        Directory.CreateDirectory(_directory);

        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);

        DrawBackground(canvas, backgroundPath, width, height);

        var hero = WallpaperLayout.Compute(width, height);
        using var typeface = FindTypeface(preferredFont);
        using var bracketPaint = CreatePaint(SKColors.White);

        // Measure and wrap with the hero's inner width, leaving room for 『』.
        var maxTextWidth = Math.Max(80, hero.HeroWidth - 2 * hero.SentencePaddingX - 2 * hero.BracketFontSize);
        using var sentenceFont = CreateFont(typeface, (float)hero.SentenceFontSize);
        var lines = WallpaperLayout.WrapText(sentence.Text, maxTextWidth, s => sentenceFont.MeasureText(s));
        var fitted = WallpaperLayout.FitSentenceFontSize(hero, lines.Count, height);
        if (fitted < hero.SentenceFontSize - 0.5)
        {
            using var smaller = CreateFont(typeface, (float)fitted);
            lines = WallpaperLayout.WrapText(sentence.Text, maxTextWidth, s => smaller.MeasureText(s));
            fitted = WallpaperLayout.FitSentenceFontSize(hero, lines.Count, height);
        }

        using var finalFont = CreateFont(typeface, (float)fitted);
        var lineHeight = (float)(fitted * WallpaperLayout.SentenceBaseLineHeight / WallpaperLayout.SentenceBaseSize);
        using var authorFont = CreateFont(typeface, (float)hero.AuthorFontSize);
        using var bracketFont = CreateFont(typeface, (float)hero.BracketFontSize);
        using var footerFont = CreateFont(typeface, (float)hero.FooterFontSize);

        var textHeight = lines.Count * lineHeight;
        var blockHeight = 2 * hero.SentencePaddingY + textHeight + hero.AuthorGap + hero.AuthorFontSize;
        var blockTop = (float)Math.Max(0, (height - blockHeight) / 2);
        var centerX = width / 2f;

        // Left / right corner brackets (30px, white, positioned by the page CSS).
        var leftBracketX = (float)(hero.HeroX + hero.SentencePaddingX * 0.25);
        var leftBracketY = blockTop + bracketFont.MeasureText(WallpaperLayout.LeftBracket) * 0.95f;
        canvas.DrawText(WallpaperLayout.LeftBracket, leftBracketX, leftBracketY, bracketFont, bracketPaint);

        var rightBracketX = (float)(hero.HeroX + hero.HeroWidth - hero.SentencePaddingX * 0.25
                                    - bracketFont.MeasureText(WallpaperLayout.RightBracket));
        // On the live page, bracket right is anchored to the sentence container's
        // bottom-right, above the author line (which is a sibling below it).
        var rightBracketY = blockTop + (float)hero.SentencePaddingY + (float)textHeight
                            - (float)hero.SentencePaddingY * 0.25f;
        canvas.DrawText(WallpaperLayout.RightBracket, rightBracketX, rightBracketY, bracketFont, bracketPaint);

        // Centered sentence lines.
        finalFont.GetFontMetrics(out var metrics);
        var baselineOffset = (lineHeight - (metrics.Descent - metrics.Ascent)) / 2f - metrics.Ascent;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var x = centerX - finalFont.MeasureText(line) / 2f;
            var y = blockTop + (float)hero.SentencePaddingY + i * lineHeight + baselineOffset;
            canvas.DrawText(line, x, y, finalFont, bracketPaint);
        }

        // Right-aligned author line (#fffc, 20px, margin-top 40px).
        var author = WallpaperLayout.AuthorLine(sentence);
        if (!string.IsNullOrWhiteSpace(author))
        {
            using var authorPaint = CreatePaint(new SKColor(0xFF, 0xFF, 0xFC, 0xCC));
            authorFont.GetFontMetrics(out var authorMetrics);
            var authorTop = blockTop + (float)hero.SentencePaddingY + (float)textHeight + (float)hero.AuthorGap;
            var authorY = authorTop + ((float)hero.AuthorFontSize - (authorMetrics.Descent - authorMetrics.Ascent)) / 2f
                          - authorMetrics.Ascent;
            var authorX = (float)(hero.HeroX + hero.HeroWidth - hero.SentencePaddingX
                                  - authorFont.MeasureText(author));
            canvas.DrawText(author, authorX, authorY, authorFont, authorPaint);
        }

        // Bottom-right official footer.
        using var footerPaint = CreatePaint(new SKColor(0xFF, 0xFF, 0xFF, 0xD9));
        var footer = WallpaperLayout.FooterText;
        var footerX = (float)(width - hero.FooterRight - footerFont.MeasureText(footer));
        var footerY = (float)(height - hero.FooterBottom - 2 * hero.Scale);
        canvas.DrawText(footer, footerX, footerY, footerFont, footerPaint);

        var slug = string.IsNullOrWhiteSpace(sentence.Uuid)
            ? "local"
            : sentence.Uuid.Replace('-', '_')[..Math.Min(12, sentence.Uuid.Length)];
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var path = Path.Combine(_directory, $"hitokoto-{slug}-{stamp}.png");
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 94);
        File.WriteAllBytes(path, data.ToArray());
        PruneOldFiles(8);
        return path;
    }

    private static void DrawBackground(SKCanvas canvas, string? backgroundPath, int width, int height)
    {
        SKBitmap? source = null;
        try
        {
            source = backgroundPath is not null && File.Exists(backgroundPath)
                ? SKBitmap.Decode(backgroundPath)
                : null;
        }
        catch
        {
            source = null;
        }

        // CSS .welcome-bg applies filter: brightness(.55) to a cover-fit image.
        using var brightness = SKColorFilter.CreateColorMatrix(
        [
            0.55f, 0, 0, 0, 0,
            0, 0.55f, 0, 0, 0,
            0, 0, 0.55f, 0, 0,
            0, 0, 0, 1, 0
        ]);
        using var paint = new SKPaint { ColorFilter = brightness };

        if (source is not null)
        {
            using (source)
            {
                var scale = Math.Max((float)width / source.Width, (float)height / source.Height);
                var dw = source.Width * scale;
                var dh = source.Height * scale;
                var rect = new SKRect((width - dw) / 2, (height - dh) / 2, (width + dw) / 2, (height + dh) / 2);
                canvas.DrawBitmap(source, rect, paint);
                return;
            }
        }

        // Offline fallback: a calm dimmed blue-slate gradient.
        using var shader = SKShader.CreateLinearGradient(
            new SKPoint(0, 0), new SKPoint(width, height),
            [new SKColor(0x18, 0x24, 0x38), new SKColor(0x2C, 0x3C, 0x52)],
            null, SKShaderTileMode.Clamp);
        using var gradientPaint = new SKPaint { Shader = shader };
        canvas.DrawRect(0, 0, width, height, gradientPaint);
    }

    private static SKTypeface FindTypeface(string? preferred)
    {
        if (!string.IsNullOrWhiteSpace(preferred))
        {
            try
            {
                if (SKTypeface.FromFamilyName(preferred) is { } chosen)
                {
                    return chosen;
                }
            }
            catch
            {
                // fall through
            }
        }
        foreach (var family in FallbackFamilies)
        {
            try
            {
                if (SKTypeface.FromFamilyName(family) is { } chosen)
                {
                    return chosen;
                }
            }
            catch
            {
                // try next
            }
        }
        try
        {
            return SKFontManager.Default.MatchCharacter('言') ?? SKTypeface.Default;
        }
        catch
        {
            return SKTypeface.Default;
        }
    }

    private static SKFont CreateFont(SKTypeface typeface, float size) =>
        new(typeface, size) { Edging = SKFontEdging.Antialias };

    private static SKPaint CreatePaint(SKColor color) =>
        new() { Color = color, IsAntialias = true };

    private void PruneOldFiles(int keep)
    {
        try
        {
            var files = Directory.GetFiles(_directory, "hitokoto-*.png")
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Skip(keep);
            foreach (var file in files)
            {
                file.Delete();
            }
        }
        catch
        {
            // Cache pruning is best-effort.
        }
    }
}
