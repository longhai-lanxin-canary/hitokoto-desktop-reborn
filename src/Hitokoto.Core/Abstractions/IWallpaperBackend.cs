namespace Hitokoto.Core.Abstractions;

/// <summary>
/// Platform wallpaper provider. Each backend reads the current wallpaper and
/// style on first use so they can be restored when the engine stops or the app exits.
/// </summary>
public interface IWallpaperBackend
{
    string DisplayName { get; }
    bool IsSupported { get; }

    /// <summary>Reads the current wallpaper path and platform-specific style token.</summary>
    bool TryGetCurrent(out string path, out string style);

    bool Set(string imagePath, string? style = null);

    bool Restore(string path, string? style = null);
}
