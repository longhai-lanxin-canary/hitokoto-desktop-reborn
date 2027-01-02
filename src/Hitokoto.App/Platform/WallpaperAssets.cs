using SkiaSharp;

namespace Hitokoto.App.Platform;

/// <summary>
/// Downloads and caches the exact background used by the hitokoto.cn welcome
/// page. The page loads it from v2-jsdelivr-proxy.hitokoto.cn with avif/webp/jpg
/// srcset variants; we prefer webp (supported by SkiaSharp on every platform)
/// and fall back to the canonical jpg, then to a local gradient.
/// </summary>
public sealed class WallpaperAssets(HttpClient httpClient, string? cacheDirectory = null)
{
    public const string OfficialBaseUrl =
        "https://v2-jsdelivr-proxy.hitokoto.cn/gh/hitokoto-osc/resources@master/pic";

    private static readonly (string File, string? VerifyMagic)[] Candidates =
    [
        ("index_background-2160p.webp", "RIFF"),
        ("index_background-1440p.webp", "RIFF"),
        ("index_background-1080p.webp", "RIFF"),
        ("index_background.jpg", null)
    ];

    private readonly string _directory = cacheDirectory ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HitokotoDesktop", "wallpaper-cache");

    public string? TryGetBackground()
    {
        foreach (var (file, _) in Candidates)
        {
            var path = Path.Combine(_directory, file);
            if (!File.Exists(path))
            {
                continue;
            }
            if (DateTimeOffset.UtcNow - File.GetLastWriteTimeUtc(path) > TimeSpan.FromDays(30))
            {
                continue;
            }
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length > 1024 && SKBitmap.Decode(bytes) is { } bitmap)
            {
                bitmap.Dispose();
                return path;
            }
        }
        return null;
    }

    /// <summary>Returns a decodable local background path, downloading it once if needed.</summary>
    public async Task<string?> EnsureBackgroundAsync(CancellationToken cancellationToken = default)
    {
        var cached = TryGetBackground();
        if (cached is not null)
        {
            return cached;
        }

        try
        {
            Directory.CreateDirectory(_directory);
        }
        catch
        {
            return null;
        }

        foreach (var (file, magic) in Candidates)
        {
            try
            {
                var bytes = await httpClient.GetByteArrayAsync($"{OfficialBaseUrl}/{file}", cancellationToken);
                if (bytes.Length < 1024)
                {
                    continue;
                }
                if (magic is not null && System.Text.Encoding.ASCII.GetString(bytes, 0, Math.Min(4, bytes.Length)) != magic)
                {
                    continue;
                }
                using var bitmap = SKBitmap.Decode(bytes);
                if (bitmap is null)
                {
                    continue;
                }
                var path = Path.Combine(_directory, file);
                await File.WriteAllBytesAsync(path, bytes, cancellationToken);
                return path;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Try next variant / offline gradient.
            }
        }
        return null;
    }
}
