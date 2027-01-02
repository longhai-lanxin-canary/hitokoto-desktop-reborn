using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Hitokoto.Core.Services;

namespace Hitokoto.App.Platform;

/// <summary>
/// Coordinates background acquisition, poster rendering and system wallpaper
/// application. The original wallpaper is captured exactly once, before the
/// first replacement, so turning the engine off or exiting can restore it.
/// </summary>
public sealed class WallpaperService(
    QuoteService quoteService,
    IWallpaperBackend backend,
    WallpaperAssets assets,
    WallpaperRenderer renderer,
    Func<(int Width, int Height)> screenSize,
    SettingsStore settingsStore)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _lastAppliedKey;

    public bool IsBackendSupported => backend.IsSupported;
    public string BackendName => backend.DisplayName;
    public string? LastImagePath => quoteService.Settings.WallpaperImagePath;

    /// <summary>Call before applying the first poster so the user's wallpaper is never lost.</summary>
    public bool CaptureOriginalIfNeeded()
    {
        var settings = quoteService.Settings;
        if (!string.IsNullOrEmpty(settings.WallpaperOriginalPath) ||
            !string.IsNullOrEmpty(settings.WallpaperOriginalStyle))
        {
            return true;
        }
        if (!backend.TryGetCurrent(out var path, out var style))
        {
            return false;
        }
        settings.WallpaperOriginalPath = path;
        settings.WallpaperOriginalStyle = style;
        settingsStore.Save(settings);
        return true;
    }

    /// <summary>Renders the current sentence and applies it as the system wallpaper.</summary>
    public async Task<string?> ApplyCurrentAsync(
        Sentence? sentence = null,
        CancellationToken cancellationToken = default,
        bool force = false)
    {
        var settings = quoteService.Settings;
        if (!settings.WallpaperEnabled || !backend.IsSupported)
        {
            return null;
        }
        CaptureOriginalIfNeeded();
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var size = screenSize();
            var target = sentence ?? quoteService.LastSentence;
            var key = $"{target.Uuid}|{target.Text}|{settings.FontFamilyName}|{size.Width}x{size.Height}";
            if (!force && _lastAppliedKey == key &&
                !string.IsNullOrEmpty(settings.WallpaperImagePath) && File.Exists(settings.WallpaperImagePath))
            {
                return settings.WallpaperImagePath;
            }

            var background = await assets.EnsureBackgroundAsync(cancellationToken);
            var path = await Task.Run(
                () => renderer.Render(target, background, settings.FontFamilyName, size.Width, size.Height),
                cancellationToken);
            if (!backend.Set(path))
            {
                return null;
            }
            _lastAppliedKey = key;
            settings.WallpaperImagePath = path;
            settingsStore.Save(settings);
            return path;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Restores the original wallpaper and clears the saved snapshot.</summary>
    public bool Restore()
    {
        var settings = quoteService.Settings;
        if (string.IsNullOrEmpty(settings.WallpaperOriginalPath) &&
            string.IsNullOrEmpty(settings.WallpaperOriginalStyle))
        {
            return false;
        }
        if (!backend.Restore(settings.WallpaperOriginalPath, settings.WallpaperOriginalStyle))
        {
            return false;
        }
        settings.WallpaperOriginalPath = string.Empty;
        settings.WallpaperOriginalStyle = string.Empty;
        settings.WallpaperImagePath = string.Empty;
        settingsStore.Save(settings);
        return true;
    }
}
