namespace Hitokoto.Core.Abstractions;

/// <summary>
/// How the widget is presented on screen. DesktopWidget uses the platform desktop
/// layer; TopDock is a system-backdrop bar pinned to the top work-area edge;
/// AlwaysOnTop is a free-floating normal window; WallpaperOverlay keeps only a
/// slim action strip on the desktop layer while the system wallpaper shows the
/// full hitokoto.cn poster board.
/// </summary>
public enum DesktopMode
{
    DesktopWidget,
    TopDock,
    AlwaysOnTop,
    WallpaperOverlay
}
