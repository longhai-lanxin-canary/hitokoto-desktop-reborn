using Hitokoto.App.ViewModels;
using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Xunit;

namespace Hitokoto.Tests;

/// <summary>
/// Regression tests for leaving wallpaper mode: choosing another display mode
/// after "Wallpaper poster + strip" must actually switch back instead of being
/// forced back into WallpaperOverlay on save.
/// </summary>
public class DisplayModeSwitchTests
{
    private static SettingsWindowViewModel CreateVm(AppSettings settings) =>
        new SettingsWindowViewModel(settings.Normalize()).Init();

    private static AppSettings WallpaperSettings() => new AppSettings
    {
        Mode = DesktopMode.WallpaperOverlay,
        DesktopMode = false,
        WallpaperEnabled = true,
        ModeBeforeWallpaper = DesktopMode.TopDock
    }.Normalize();

    [Theory]
    [InlineData(DesktopMode.TopDock)]
    [InlineData(DesktopMode.AlwaysOnTop)]
    [InlineData(DesktopMode.DesktopWidget)]
    public void Choosing_another_mode_from_wallpaper_mode_saves_that_mode(DesktopMode target)
    {
        var vm = CreateVm(WallpaperSettings());
        Assert.Equal(DesktopMode.WallpaperOverlay, vm.SelectedDisplayMode!.Mode);
        Assert.True(vm.WallpaperEnabled);

        vm.SelectedDisplayMode = vm.DisplayModes.First(m => m.Mode == target);

        Assert.False(vm.WallpaperEnabled);
        Assert.Equal(target, vm.SelectedDisplayMode!.Mode);

        AppSettings? saved = null;
        vm.Saved += s => saved = s;
        vm.SaveCommand.Execute(null);

        Assert.NotNull(saved);
        Assert.Equal(target, saved!.Mode);
        Assert.False(saved.WallpaperEnabled);
        Assert.Equal(target == DesktopMode.DesktopWidget, saved.DesktopMode);
        Assert.NotEqual(DesktopMode.WallpaperOverlay, saved.ModeBeforeWallpaper);
    }

    [Fact]
    public void Re_enabling_wallpaper_engine_returns_to_wallpaper_mode()
    {
        var dock = new AppSettings
        {
            Mode = DesktopMode.TopDock,
            DesktopMode = false,
            WallpaperEnabled = false,
            ModeBeforeWallpaper = DesktopMode.TopDock
        }.Normalize();
        var vm = CreateVm(dock);

        vm.WallpaperEnabled = true;

        Assert.Equal(DesktopMode.WallpaperOverlay, vm.SelectedDisplayMode!.Mode);

        AppSettings? saved = null;
        vm.Saved += s => saved = s;
        vm.SaveCommand.Execute(null);

        Assert.NotNull(saved);
        Assert.Equal(DesktopMode.WallpaperOverlay, saved!.Mode);
        Assert.True(saved.WallpaperEnabled);
        Assert.Equal(DesktopMode.TopDock, saved.ModeBeforeWallpaper);
    }

    [Fact]
    public void Selecting_wallpaper_mode_enables_the_engine()
    {
        var vm = CreateVm(new AppSettings { Mode = DesktopMode.TopDock }.Normalize());
        Assert.False(vm.WallpaperEnabled);

        vm.SelectedDisplayMode = vm.DisplayModes.First(m => m.Mode == DesktopMode.WallpaperOverlay);

        Assert.True(vm.WallpaperEnabled);
    }

    [Fact]
    public void Unchecking_wallpaper_engine_falls_back_to_the_previous_mode()
    {
        var vm = CreateVm(WallpaperSettings());

        vm.WallpaperEnabled = false;

        Assert.Equal(DesktopMode.TopDock, vm.SelectedDisplayMode!.Mode);
    }

    [Fact]
    public void Leaving_wallpaper_then_reselecting_it_before_save_keeps_wallpaper_mode()
    {
        var vm = CreateVm(WallpaperSettings());
        vm.SelectedDisplayMode = vm.DisplayModes.First(m => m.Mode == DesktopMode.TopDock);
        vm.SelectedDisplayMode = vm.DisplayModes.First(m => m.Mode == DesktopMode.WallpaperOverlay);

        Assert.True(vm.WallpaperEnabled);
        AppSettings? saved = null;
        vm.Saved += s => saved = s;
        vm.SaveCommand.Execute(null);
        Assert.Equal(DesktopMode.WallpaperOverlay, saved!.Mode);
        Assert.True(saved.WallpaperEnabled);
    }

    [Fact]
    public void Save_policy_lets_a_non_wallpaper_mode_win_and_reports_leaving_wallpaper()
    {
        var previous = WallpaperSettings();
        var updated = new AppSettings
        {
            Mode = DesktopMode.TopDock,
            DesktopMode = false,
            // Even if a stale flag slips through, the chosen mode wins.
            WallpaperEnabled = true,
            ModeBeforeWallpaper = DesktopMode.TopDock
        };

        var leaving = DisplayModePolicy.Apply(previous, updated);

        Assert.True(leaving);
        Assert.Equal(DesktopMode.TopDock, updated.Mode);
        Assert.False(updated.WallpaperEnabled);
        Assert.False(updated.DesktopMode);
    }

    [Fact]
    public void Save_policy_entering_wallpaper_mode_remembers_the_previous_mode()
    {
        var previous = new AppSettings { Mode = DesktopMode.TopDock, WallpaperEnabled = false }.Normalize();
        var updated = new AppSettings { Mode = DesktopMode.WallpaperOverlay, WallpaperEnabled = true };

        var leaving = DisplayModePolicy.Apply(previous, updated);

        Assert.False(leaving);
        Assert.True(updated.WallpaperEnabled);
        Assert.False(updated.DesktopMode);
        Assert.Equal(DesktopMode.TopDock, updated.ModeBeforeWallpaper);
    }

    [Fact]
    public void Save_policy_keeping_wallpaper_mode_keeps_the_stored_fallback_mode()
    {
        var previous = WallpaperSettings();
        var updated = new AppSettings
        {
            Mode = DesktopMode.WallpaperOverlay,
            WallpaperEnabled = false,
            ModeBeforeWallpaper = DesktopMode.TopDock
        };

        var leaving = DisplayModePolicy.Apply(previous, updated);

        Assert.False(leaving);
        Assert.True(updated.WallpaperEnabled);
        Assert.Equal(DesktopMode.TopDock, updated.ModeBeforeWallpaper);
    }
}
