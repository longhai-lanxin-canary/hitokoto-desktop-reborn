using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Hitokoto.Core.Services;
using Xunit;

namespace Hitokoto.Tests;

public class WallpaperLayoutTests
{
    [Fact]
    public void Compute_mirrors_official_welcome_layout_at_1080p()
    {
        var hero = WallpaperLayout.Compute(1920, 1080);
        Assert.Equal(1.0, hero.Scale, 3);
        Assert.Equal(1920 / 2.0, hero.HeroX + hero.HeroWidth / 2, 1); // horizontally centered
        Assert.Equal(1920 * 0.55, hero.HeroWidth, 1);
        Assert.Equal(36.8, hero.SentenceFontSize, 3);
        Assert.Equal(50, hero.LineHeight, 3);
        Assert.Equal(20, hero.AuthorFontSize, 3);
        Assert.Equal(40, hero.AuthorGap, 3);
        Assert.Equal(30, hero.BracketFontSize, 3);
        Assert.Equal(13, hero.FooterFontSize, 3);
    }

    [Fact]
    public void Compute_scales_with_screen_resolution()
    {
        var hero = WallpaperLayout.Compute(3840, 2160);
        Assert.Equal(2.0, hero.Scale, 3);
        Assert.Equal(73.6, hero.SentenceFontSize, 3);
        Assert.Equal(3840 * 0.55, hero.HeroWidth, 1);
    }

    [Fact]
    public void Author_line_matches_welcome_page_format()
    {
        Assert.Equal(" —— 一言「一言开发者中心」",
            WallpaperLayout.AuthorLine(new Sentence { FromWho = "一言", From = "一言开发者中心" }));
        Assert.Equal(" —— 侠名", WallpaperLayout.AuthorLine(new Sentence { From = "侠名" }));
    }

    [Fact]
    public void WrapText_preserves_every_rune_and_respects_max_width()
    {
        var text = "山中何事？松花酿酒，春水煎茶。" + new string('言', 40);
        var lines = WallpaperLayout.WrapText(text, 100, s => s.Length * 20.0);
        Assert.Equal(text.Length, lines.Sum(l => l.Length));
        Assert.All(lines, l => Assert.True(l.Length * 20.0 <= 100));
    }

    [Fact]
    public void FitSentenceFontSize_shrinks_for_very_long_quotes()
    {
        var hero = WallpaperLayout.Compute(1920, 1080);
        Assert.Equal(hero.SentenceFontSize, WallpaperLayout.FitSentenceFontSize(hero, 2, 1080), 3);
        Assert.True(WallpaperLayout.FitSentenceFontSize(hero, 20, 1080) < hero.SentenceFontSize);
    }

    [Fact]
    public void Settings_normalize_keeps_wallpaper_fields_and_accepts_overlay_mode()
    {
        var settings = new AppSettings
        {
            Mode = DesktopMode.WallpaperOverlay,
            WallpaperEnabled = true,
            WallpaperRestoreOnExit = false,
            WallpaperOriginalPath = "C:\\Users\\me\\old.png",
            WallpaperImagePath = new string('x', 2000),
            ModeBeforeWallpaper = (DesktopMode)99
        }.Normalize();

        Assert.Equal(DesktopMode.WallpaperOverlay, settings.Mode);
        Assert.True(settings.WallpaperEnabled);
        Assert.False(settings.WallpaperRestoreOnExit);
        Assert.Equal("C:\\Users\\me\\old.png", settings.WallpaperOriginalPath);
        Assert.Equal(string.Empty, settings.WallpaperImagePath);
        Assert.Equal(DesktopMode.AlwaysOnTop, settings.ModeBeforeWallpaper);
        Assert.False(settings.DesktopMode);
    }
}
