using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;

namespace Hitokoto.App.ViewModels;

/// <summary>
/// Keeps display mode and the wallpaper engine consistent on save. The display
/// mode is authoritative: WallpaperOverlay requires the engine on, and picking
/// any other mode turns the engine off instead of forcing wallpaper mode back.
/// </summary>
public static class DisplayModePolicy
{
    /// <returns>True when this save leaves wallpaper mode while the engine was on.</returns>
    public static bool Apply(AppSettings previous, AppSettings updated)
    {
        var wasWallpaper = previous.WallpaperEnabled
                           || previous.Mode == DesktopMode.WallpaperOverlay;
        if (updated.Mode == DesktopMode.WallpaperOverlay)
        {
            updated.WallpaperEnabled = true;
            updated.DesktopMode = false;
            if (!wasWallpaper)
            {
                updated.ModeBeforeWallpaper = previous.Mode == DesktopMode.WallpaperOverlay
                    ? DesktopMode.DesktopWidget
                    : previous.Mode;
            }
            return false;
        }

        updated.WallpaperEnabled = false;
        updated.DesktopMode = updated.Mode == DesktopMode.DesktopWidget;
        return wasWallpaper;
    }
}
