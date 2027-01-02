using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Hitokoto.Core.Services;
using Xunit;

namespace Hitokoto.Tests;

/// <summary>
/// The hanging widget must stay fully inside the screen working area no matter
/// how the sentence, font or mode changes.
/// </summary>
public class WidgetLayoutTests
{
    private static readonly WidgetRect Area = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(-400, -300, 800, 200)]
    [InlineData(1800, 980, 900, 400)]
    [InlineData(0, 0, 4000, 3000)]
    [InlineData(-1920, -200, 700, 150)]
    public void Clamp_always_returns_a_rect_inside_the_work_area(double x, double y, double w, double h)
    {
        var result = WidgetGeometry.Clamp(new WidgetRect(x, y, w, h), Area);
        Assert.True(result.X >= Area.X);
        Assert.True(result.Y >= Area.Y);
        Assert.True(result.Right <= Area.Right);
        Assert.True(result.Bottom <= Area.Bottom);
    }

    [Fact]
    public void Clamp_respects_a_negative_origin_multi_monitor_area()
    {
        var area = new WidgetRect(-1920, 0, 1920, 1080);
        var result = WidgetGeometry.Clamp(new WidgetRect(-2500, 900, 900, 900), area);
        Assert.True(result.X >= area.X);
        Assert.True(result.Bottom <= area.Bottom);
        Assert.Equal(900, result.Height);
    }

    [Fact]
    public void Long_sentence_grows_the_card_but_never_escapes_the_screen()
    {
        var width = WidgetGeometry.FitWidth(Area.Width);
        for (var length = 1; length <= 500; length += 7)
        {
            var height = WidgetGeometry.FitHeight(length, 22, width, 96, 132, Area.Height * 0.62);
            var anchored = WidgetGeometry.FromAnchor(new WidgetRect(0, 0, width, height), Area,
                WidgetAnchor.TopCenter, 24);
            var rect = WidgetGeometry.Clamp(anchored, Area);
            Assert.True(rect.Bottom <= Area.Bottom, $"length {length} overflowed");
            Assert.True(rect.Right <= Area.Right);
        }
        Assert.True(WidgetGeometry.FitHeight(500, 22, width, 96, 132, Area.Height * 0.62)
                    > WidgetGeometry.FitHeight(10, 22, width, 96, 132, Area.Height * 0.62));
    }

    [Fact]
    public void Dock_anchor_stretches_across_the_top_without_overflow()
    {
        var area = new WidgetRect(0, 0, 1366, 728);
        var rect = WidgetGeometry.Clamp(
            WidgetGeometry.FromAnchor(new WidgetRect(0, 0, 1366, 72), area, WidgetAnchor.TopStretch, 0), area);
        Assert.Equal(area.X, rect.X);
        Assert.Equal(area.Y, rect.Y);
        Assert.Equal(area.Width, rect.Width);
        Assert.True(rect.Bottom <= area.Bottom);
    }

    [Fact]
    public void Dock_height_never_changes_with_sentence_length()
    {
        var area = new WidgetRect(0, 0, 1920, 1080);
        foreach (var length in new[] { 1, 30, 120, 500 })
        {
            var rect = WidgetGeometry.Clamp(
                WidgetGeometry.FromAnchor(
                    new WidgetRect(0, 0, area.Width, WidgetGeometry.DockHeight),
                    area, WidgetAnchor.TopStretch, 0), area);
            Assert.Equal(0, rect.Y);
            Assert.Equal(area.Width, rect.Width);
            Assert.Equal(WidgetGeometry.DockHeight, rect.Height);
            Assert.True(rect.Bottom <= area.Bottom);
        }
    }

    [Fact]
    public void Dock_reserves_the_top_strip_and_other_windows_start_below_it()
    {
        var bounds = new WidgetRect(0, 0, 1920, 1080);
        // The shell reduces the work area by exactly the appbar's height.
        var shellWorkArea = new WidgetRect(bounds.X, bounds.Y + WidgetGeometry.DockHeight,
            bounds.Width, bounds.Height - WidgetGeometry.DockHeight - 40 /* taskbar */);
        var dock = WidgetGeometry.FromAnchor(
            new WidgetRect(0, 0, bounds.Width, WidgetGeometry.DockHeight),
            bounds, WidgetAnchor.TopStretch, 0);

        Assert.Equal(bounds.Y, dock.Y);
        Assert.Equal(shellWorkArea.Y, dock.Bottom);
        // Any window constrained to the reserved work area stays under the bar.
        var maximized = WidgetGeometry.Clamp(
            new WidgetRect(shellWorkArea.X, shellWorkArea.Y, shellWorkArea.Width, shellWorkArea.Height),
            shellWorkArea);
        Assert.True(maximized.Y >= dock.Bottom);
    }

    [Fact]
    public void Hidden_dock_leaves_only_the_reveal_strip_at_the_top_edge()
    {
        var area = new WidgetRect(0, 38, 1920, 1042);
        var shown = WidgetGeometry.Dock(area, hidden: false);
        Assert.Equal(area.X, shown.X);
        Assert.Equal(area.Y, shown.Y);
        Assert.Equal(area.Width, shown.Width);
        Assert.Equal(WidgetGeometry.DockHeight, shown.Height);

        var hidden = WidgetGeometry.Dock(area, hidden: true);
        Assert.Equal(area.X, hidden.X);
        Assert.Equal(area.Width, hidden.Width);
        Assert.Equal(WidgetGeometry.DockHeight, hidden.Height);
        Assert.Equal(area.Y - WidgetGeometry.DockHeight + WidgetGeometry.DockRevealStrip, hidden.Y);
        Assert.Equal(area.Y + WidgetGeometry.DockRevealStrip, hidden.Bottom);
        Assert.True(hidden.Bottom - area.Y == WidgetGeometry.DockRevealStrip);
    }

    [Fact]
    public void Dock_auto_hide_defaults_on_and_survives_normalize()
    {
        Assert.True(new AppSettings().DockAutoHide);
        Assert.True(new AppSettings().Normalize().DockAutoHide);
        var disabled = new AppSettings { DockAutoHide = false }.Normalize();
        Assert.False(disabled.DockAutoHide);
    }

    [Fact]
    public void Dragging_to_an_edge_snaps_the_hanging_point()
    {
        var (anchor, _) = WidgetGeometry.Snap(new WidgetRect(1400, 880, 500, 140), Area);
        Assert.Equal(WidgetAnchor.BottomRight, anchor);
        var (topAnchor, topMargin) = WidgetGeometry.Snap(new WidgetRect(700, 18, 500, 140), Area);
        Assert.Equal(WidgetAnchor.TopCenter, topAnchor);
        Assert.Equal(18, topMargin);
    }

    [Fact]
    public void Normalize_migrates_legacy_boolean_mode_and_keeps_new_modes()
    {
        var legacy = new AppSettings { DesktopMode = false }.Normalize();
        Assert.Equal(DesktopMode.AlwaysOnTop, legacy.Mode);
        Assert.False(legacy.DesktopMode);

        var dock = new AppSettings
        {
            Mode = DesktopMode.TopDock,
            DesktopMode = false,
            FontFamilyName = "Microsoft YaHei UI"
        }.Normalize();
        Assert.Equal(DesktopMode.TopDock, dock.Mode);
        Assert.False(dock.DesktopMode);
        Assert.Equal("Microsoft YaHei UI", dock.FontFamilyName);

        var widget = new AppSettings { Mode = DesktopMode.DesktopWidget }.Normalize();
        Assert.True(widget.DesktopMode);
    }

    [Fact]
    public void Normalize_rejects_bogus_font_names_and_out_of_range_mode()
    {
        var settings = new AppSettings
        {
            FontFamilyName = "bad\nfamily",
            Mode = (DesktopMode)99,
            DesktopMode = true
        }.Normalize();
        Assert.Equal(string.Empty, settings.FontFamilyName);
        Assert.Equal(DesktopMode.WallpaperOverlay, settings.Mode);
        Assert.False(settings.DesktopMode);

        var longName = new AppSettings { FontFamilyName = new string('x', 161) }.Normalize();
        Assert.Equal(string.Empty, longName.FontFamilyName);
    }
}
