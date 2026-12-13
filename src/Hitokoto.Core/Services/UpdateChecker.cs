using System.Reflection;

namespace Hitokoto.Core.Services;

public sealed record UpdateCheckResult(
    string CurrentVersion,
    string? LatestVersion,
    string ReleasesUrl,
    bool IsUpdateAvailable);

/// <summary>
/// Lightweight update checker backed by GitHub Releases, without a server or a
/// packaged installer framework. It follows the /releases/latest redirect and
/// reads the tag from the final URL, so it never touches the rate-limited
/// GitHub REST API (60 requests/hour/IP for anonymous callers).
///
/// This is a notifier, not a self-updater: when a newer tag exists the user is
/// sent to the release page to download the package manually.
/// </summary>
public sealed class UpdateChecker
{
    public const string Repository = "longhai-lanxin-canary/hitokoto-desktop-reborn";

    private readonly HttpClient _httpClient;
    private readonly string _currentVersion;

    public UpdateChecker(HttpClient httpClient, string? currentVersion = null)
    {
        _httpClient = httpClient;
        _currentVersion = currentVersion
            ?? Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3)
            ?? "0.0.0";
    }

    public string ReleasesUrl => $"https://github.com/{Repository}/releases/latest";
    public string CurrentVersion => _currentVersion;

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, ReleasesUrl);
            using var response = await _httpClient.SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            var finalUrl = response.RequestMessage?.RequestUri?.ToString()
                           ?? response.Headers.Location?.ToString()
                           ?? ReleasesUrl;
            var tag = ParseTag(finalUrl);
            return new UpdateCheckResult(
                _currentVersion, tag, ReleasesUrl,
                tag is not null && IsNewer(tag, _currentVersion));
        }
        catch (Exception)
        {
            // Offline, timeout or unusual redirect layout: fail silently.
            return new UpdateCheckResult(_currentVersion, null, ReleasesUrl, false);
        }
    }

    /// <summary>Extracts the tag from a .../releases/tag/&lt;tag&gt; URL.</summary>
    public static string? ParseTag(string url)
    {
        const string marker = "/releases/tag/";
        var index = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }
        var tag = url[(index + marker.Length)..].Trim().TrimEnd('/');
        var cut = tag.IndexOfAny(new[] { '?', '#' });
        if (cut >= 0)
        {
            tag = tag[..cut];
        }
        return tag.Length == 0 ? null : Uri.UnescapeDataString(tag);
    }

    /// <summary>Compares a release tag with the running version. Pre-releases are ignored.</summary>
    public static bool IsNewer(string latestTag, string currentVersion) =>
        TryParseVersion(latestTag, out var latest)
        && TryParseVersion(currentVersion, out var current)
        && latest > current;

    private static bool TryParseVersion(string value, out Version version)
    {
        var text = value.Trim();
        if (text.StartsWith('v') || text.StartsWith('V'))
        {
            text = text[1..];
        }
        if (text.Contains('-'))
        {
            version = new Version(0, 0, 0);
            return false;
        }
        if (text.Split('.').Length == 2)
        {
            text += ".0";
        }
#pragma warning disable CS8601 // Version.TryParse assigns a non-null value on success
        return Version.TryParse(text, out version);
#pragma warning restore CS8601
    }
}
