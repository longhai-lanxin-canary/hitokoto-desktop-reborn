using DisplayModeEnum = Hitokoto.Core.Abstractions.DesktopMode;

namespace Hitokoto.Core.Models;

public sealed class AppSettings
{
    /// <summary>Documented global line is 2 QPS; 5s minimum keeps us far below it.</summary>
    public int IntervalSeconds { get; set; } = 30;

    /// <summary>Official API allows repeated c parameters, e.g. ?c=a&amp;c=c.</summary>
    public List<string> Categories { get; set; } = [];

    /// <summary>Legacy single-category field (pre-0.2). Migrated into Categories by Normalize().</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>min_length, inclusive. API default is 0.</summary>
    public int MinLength { get; set; }

    /// <summary>max_length, inclusive. API default is 30, too short for a wide widget.</summary>
    public int MaxLength { get; set; } = 100;

    /// <summary>0 = global line, 1 = international line, 2 = custom instance.</summary>
    public int ApiLine { get; set; }

    public string ApiBaseUrl { get; set; } = SentenceCategories.GlobalEndpoint;

    public int FontSize { get; set; } = 28;

    /// <summary>Empty means the app default (Inter + system fallback).</summary>
    public string FontFamilyName { get; set; } = string.Empty;

    public double Opacity { get; set; } = 0.85;

    /// <summary>0 = desktop widget, 1 = top dock, 2 = always on top, 3 = wallpaper overlay.</summary>
    public DisplayModeEnum Mode { get; set; } = DisplayModeEnum.DesktopWidget;

    /// <summary>
    /// Top dock auto-hide: the bar tucks away above the edge, frees the work
    /// area it would otherwise reserve, and slides back when the pointer touches
    /// the top edge (same idea as the taskbar's auto-hide).
    /// </summary>
    public bool DockAutoHide { get; set; } = true;

    /// <summary>Render the hitokoto.cn poster board and set it as the system wallpaper on every refresh.</summary>
    public bool WallpaperEnabled { get; set; }

    /// <summary>Restore the original system wallpaper when the feature is turned off or the app exits.</summary>
    public bool WallpaperRestoreOnExit { get; set; } = true;

    /// <summary>Original system wallpaper captured before the first wallpaper application.</summary>
    public string WallpaperOriginalPath { get; set; } = string.Empty;

    /// <summary>Original platform wallpaper style (Windows WallpaperStyle|TileWallpaper, etc.).</summary>
    public string WallpaperOriginalStyle { get; set; } = string.Empty;

    /// <summary>Most recently generated wallpaper PNG, reused on startup / overlay-only mode.</summary>
    public string WallpaperImagePath { get; set; } = string.Empty;

    /// <summary>Previous non-wallpaper mode, restored when the wallpaper engine is switched off.</summary>
    public DisplayModeEnum ModeBeforeWallpaper { get; set; } = DisplayModeEnum.DesktopWidget;

    /// <summary>Legacy boolean (pre-0.2.1). Kept in sync with Mode by Normalize().</summary>
    public bool DesktopMode { get; set; } = true;
    public bool StartWithSystem { get; set; }
    public string Language { get; set; } = "zh-CN";
    public int WindowWidth { get; set; } = 960;
    public int WindowHeight { get; set; } = 190;

    /// <summary>
    /// Validates persisted settings and migrates the legacy single-category value.
    /// Called on load and on save so that no invalid request ever reaches the API.
    /// </summary>
    public AppSettings Normalize()
    {
        IntervalSeconds = Math.Clamp(IntervalSeconds, 5, 3600);
        FontSize = Math.Clamp(FontSize, 12, 72);
        Opacity = Math.Clamp(Opacity, 0.1, 1.0);
        ApiLine = Math.Clamp(ApiLine, 0, 2);

        var name = FontFamilyName ?? string.Empty;
        FontFamilyName = name.Length <= 160 && !name.Any(char.IsControl) ? name.Trim() : string.Empty;

        // Old settings files only had the boolean. A missing Mode defaults to
        // DesktopWidget, so bootstrap from the legacy flag before keeping them in sync.
        if (Mode == DisplayModeEnum.DesktopWidget && !DesktopMode)
        {
            Mode = DisplayModeEnum.AlwaysOnTop;
        }
        Mode = (DisplayModeEnum)Math.Clamp((int)Mode, 0, Enum.GetValues<DisplayModeEnum>().Length - 1);
        DesktopMode = Mode == DisplayModeEnum.DesktopWidget;
        ModeBeforeWallpaper = (DisplayModeEnum)Math.Clamp((int)ModeBeforeWallpaper, 0, (int)DisplayModeEnum.AlwaysOnTop);
        WallpaperOriginalPath = CleanPath(WallpaperOriginalPath);
        WallpaperOriginalStyle = CleanPath(WallpaperOriginalStyle);
        WallpaperImagePath = CleanPath(WallpaperImagePath);

        if (ApiLine != 2)
        {
            ApiBaseUrl = ApiLine == 1
                ? SentenceCategories.InternationalEndpoint
                : SentenceCategories.GlobalEndpoint;
        }
        else if (!IsAcceptableEndpoint(ApiBaseUrl))
        {
            ApiBaseUrl = SentenceCategories.GlobalEndpoint;
            ApiLine = 0;
        }

        var migrated = Categories?
            .Where(SentenceCategories.IsValid)
            .Distinct()
            .OrderBy(c => c)
            .ToList() ?? [];

        // Legacy clients stored "a", "a,c" or "a&c" in a single string.
        if (migrated.Count == 0 && !string.IsNullOrWhiteSpace(Category))
        {
            migrated = Category
                .Split(['&', ',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(SentenceCategories.IsValid)
                .Distinct()
                .OrderBy(c => c)
                .ToList();
        }

        Categories = migrated;
        Category = string.Empty;

        MinLength = Math.Clamp(MinLength, 0, 500);
        MaxLength = Math.Clamp(MaxLength, 0, 500);
        if (MaxLength < MinLength)
        {
            (MinLength, MaxLength) = (MaxLength, MinLength);
        }

        WindowWidth = Math.Clamp(WindowWidth, 320, 4000);
        WindowHeight = Math.Clamp(WindowHeight, 60, 600);
        return this;
    }

    /// <summary>
    /// HSTS preload means official endpoints are HTTPS-only; a self-hosted
    /// instance is the only case where plain HTTP on localhost makes sense.
    /// </summary>
    public static bool IsAcceptableEndpoint(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }
        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return true;
        }
        return uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback;
    }

    private static string CleanPath(string? value)
    {
        var text = value ?? string.Empty;
        return text.Length <= 1024 && !text.Any(char.IsControl) ? text.Trim() : string.Empty;
    }
}
