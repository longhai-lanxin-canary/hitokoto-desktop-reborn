using Lang = Hitokoto.Core.Localization.Language;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

/// <summary>
/// Selects the system wallpaper backend for the current OS.
/// </summary>
public static class WallpaperBackendFactory
{
    public static IWallpaperBackend Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsWallpaperBackend();
        }
        if (OperatingSystem.IsMacOS())
        {
            return new MacWallpaperBackend();
        }
        if (OperatingSystem.IsLinux())
        {
            return new LinuxWallpaperBackend();
        }
        return new UnsupportedWallpaperBackend();
    }
}

public sealed class UnsupportedWallpaperBackend : IWallpaperBackend
{
    public string DisplayName => Lang.Pick("当前系统不支持壁纸设置", "Wallpaper changes are not supported on this system");
    public bool IsSupported => false;
    public bool TryGetCurrent(out string path, out string style) { path = string.Empty; style = string.Empty; return false; }
    public bool Set(string imagePath, string? style = null) => false;
    public bool Restore(string path, string? style = null) => false;
}

/// <summary>
/// Windows: SPI_GETDESKWALLPAPER / SPI_SETDESKWALLPAPER plus the HKCU Desktop
/// WallpaperStyle / TileWallpaper pair so "Fill" is restored accurately.
/// </summary>
public sealed class WindowsWallpaperBackend : IWallpaperBackend
{
    private const uint SPI_SETDESKWALLPAPER = 0x0014;
    private const uint SPI_GETDESKWALLPAPER = 0x0073;
    private const uint SPIF_UPDATEINIFILE = 0x01;
    private const uint SPIF_SENDCHANGE = 0x02;
    private const string DesktopKey = @"Control Panel\Desktop";

    public string DisplayName => Lang.Pick("Windows 系统壁纸", "Windows system wallpaper");
    public bool IsSupported => OperatingSystem.IsWindows();

    public bool TryGetCurrent(out string path, out string style)
    {
        path = string.Empty;
        style = string.Empty;
        if (!IsSupported)
        {
            return false;
        }
        var buffer = new StringBuilder(1024);
        if (!SystemParametersInfoGet(SPI_GETDESKWALLPAPER, (uint)buffer.Capacity, buffer, 0))
        {
            return false;
        }
        path = buffer.ToString();
        style = ReadStyle();
        return true;
    }

    public bool Set(string imagePath, string? style = null)
    {
        if (!IsSupported || !File.Exists(imagePath))
        {
            return false;
        }
        WriteStyle(style ?? "10|0");
        return SystemParametersInfoSet(SPI_SETDESKWALLPAPER, 0, imagePath, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
    }

    public bool Restore(string path, string? style = null)
    {
        if (!IsSupported)
        {
            return false;
        }
        WriteStyle(string.IsNullOrWhiteSpace(style) ? "10|0" : style);
        return SystemParametersInfoSet(SPI_SETDESKWALLPAPER, 0, path ?? string.Empty,
            SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
    }

    private static string ReadStyle()
    {
        if (!OperatingSystem.IsWindows())
        {
            return "10|0";
        }
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(DesktopKey);
            var wallpaperStyle = key?.GetValue("WallpaperStyle")?.ToString() ?? "10";
            var tile = key?.GetValue("TileWallpaper")?.ToString() ?? "0";
            return $"{wallpaperStyle}|{tile}";
        }
        catch
        {
            return "10|0";
        }
    }

    private static void WriteStyle(string style)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(DesktopKey);
            var parts = style.Split('|');
            key.SetValue("WallpaperStyle", parts.Length > 0 && parts[0].Length > 0 ? parts[0] : "10");
            key.SetValue("TileWallpaper", parts.Length > 1 && parts[1].Length > 0 ? parts[1] : "0");
        }
        catch
        {
            // SystemParametersInfo can still apply the image with the current style.
        }
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode,
        ExactSpelling = true, SetLastError = true)]
    private static extern bool SystemParametersInfoGet(uint action, uint param, StringBuilder value, uint winIni);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode,
        ExactSpelling = true, SetLastError = true)]
    private static extern bool SystemParametersInfoSet(uint action, uint param, string value, uint winIni);
}

/// <summary>macOS: System Events AppleScript for reading/writing desktop picture.</summary>
public sealed class MacWallpaperBackend : IWallpaperBackend
{
    public string DisplayName => Lang.Pick("macOS 系统壁纸", "macOS system wallpaper");
    public bool IsSupported => OperatingSystem.IsMacOS();

    public bool TryGetCurrent(out string path, out string style)
    {
        path = string.Empty;
        style = string.Empty;
        if (!IsSupported)
        {
            return false;
        }
        var result = RunAppleScript("tell application \"System Events\" to get picture of current desktop");
        if (result is null)
        {
            return false;
        }
        path = result.Trim().Trim('"');
        if (path.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            path = new Uri(path).LocalPath;
        }
        return path.Length > 0;
    }

    public bool Set(string imagePath, string? style = null) => Apply(imagePath);

    public bool Restore(string path, string? style = null) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path) && Apply(path);

    private static bool Apply(string path)
    {
        if (!OperatingSystem.IsMacOS() || !File.Exists(path))
        {
            return false;
        }
        var escaped = path.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var output = RunAppleScript(
            $"tell application \"System Events\" to set picture of every desktop to POSIX file \"{escaped}\"");
        return output is not null;
    }

    private static string? RunAppleScript(string script)
    {
        try
        {
            var psi = new ProcessStartInfo("/usr/bin/osascript")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-e");
            psi.ArgumentList.Add(script);
            using var process = Process.Start(psi);
            if (process is null)
            {
                return null;
            }
            var stdout = process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            return process.WaitForExit(10000) && process.ExitCode == 0 ? stdout : null;
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>
/// Linux: GNOME (gsettings), KDE Plasma (plasma-apply-wallpaperimage),
/// XFCE (xfconf-query). Other desktops degrade gracefully to overlay-only.
/// </summary>
public sealed class LinuxWallpaperBackend : IWallpaperBackend
{
    public string DisplayName => Lang.Pick("Linux 系统壁纸", "Linux system wallpaper");
    public bool IsSupported => OperatingSystem.IsLinux() && DetectDesktop() != LinuxDesktop.Unknown;

    private enum LinuxDesktop { Gnome, Kde, Xfce, Unknown }

    public bool TryGetCurrent(out string path, out string style)
    {
        path = string.Empty;
        style = string.Empty;
        if (!IsSupported)
        {
            return false;
        }
        switch (DetectDesktop())
        {
            case LinuxDesktop.Gnome:
                var uri = Run("gsettings", "get", "org.gnome.desktop.background", "picture-uri")?.Trim().Trim('\'');
                if (!string.IsNullOrWhiteSpace(uri) && uri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    path = new Uri(uri).LocalPath;
                }
                style = uri ?? string.Empty;
                return !string.IsNullOrWhiteSpace(uri);
            case LinuxDesktop.Xfce:
                var first = Run("xfconf-query", "-c", "xfce4-desktop", "-l")?
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault(l => l.EndsWith("/image-path", StringComparison.Ordinal));
                if (first is null)
                {
                    return false;
                }
                path = Run("xfconf-query", "-c", "xfce4-desktop", "-p", first)?.Trim() ?? string.Empty;
                style = first;
                return path.Length > 0;
            case LinuxDesktop.Kde:
                path = ParseKdeImage();
                style = string.Empty;
                return path.Length > 0;
            default:
                return false;
        }
    }

    public bool Set(string imagePath, string? style = null) => Apply(imagePath);

    public bool Restore(string path, string? style = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }
        return DetectDesktop() switch
        {
            LinuxDesktop.Gnome => Run("gsettings", "set", "org.gnome.desktop.background", "picture-uri", style ?? ToFileUri(path)) is not null,
            LinuxDesktop.Xfce => Run("xfconf-query", "-c", "xfce4-desktop", "-p",
                string.IsNullOrWhiteSpace(style) ? "/backdrop/screen0/monitor0/image-path" : style, "-s", path) is not null,
            LinuxDesktop.Kde => Apply(path),
            _ => false
        };
    }

    private static bool Apply(string path)
    {
        if (!OperatingSystem.IsLinux() || DetectDesktop() == LinuxDesktop.Unknown || !File.Exists(path))
        {
            return false;
        }
        switch (DetectDesktop())
        {
            case LinuxDesktop.Gnome:
                var uri = ToFileUri(path);
                var main = Run("gsettings", "set", "org.gnome.desktop.background", "picture-uri", uri);
                // Also update the dark variant so switching theme keeps the quote.
                Run("gsettings", "set", "org.gnome.desktop.background", "picture-uri-dark", uri);
                return main is not null;
            case LinuxDesktop.Kde:
                return Run("plasma-apply-wallpaperimage", path) is not null;
            case LinuxDesktop.Xfce:
                var lines = Run("xfconf-query", "-c", "xfce4-desktop", "-l")?
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Where(l => l.EndsWith("/image-path", StringComparison.Ordinal))
                    .ToArray() ?? [];
                var ok = false;
                foreach (var line in lines)
                {
                    ok |= Run("xfconf-query", "-c", "xfce4-desktop", "-p", line, "-s", path) is not null;
                    var styleKey = line[..^"/image-path".Length] + "/image-style";
                    Run("xfconf-query", "-c", "xfce4-desktop", "-p", styleKey, "-s", "3"); // stretched/fill
                }
                return ok;
            default:
                return false;
        }
    }

    private static string ToFileUri(string path) => new Uri(path).AbsoluteUri;

    private static string ParseKdeImage()
    {
        try
        {
            var config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".config", "plasma-org.kde.plasma.desktop-appletsrc");
            if (!File.Exists(config))
            {
                return string.Empty;
            }
            foreach (var line in File.ReadLines(config))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("Image=", StringComparison.OrdinalIgnoreCase))
                {
                    var value = trimmed["Image=".Length..].Trim();
                    return value.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
                        ? new Uri(value).LocalPath : value;
                }
            }
        }
        catch
        {
            // ignore
        }
        return string.Empty;
    }

    private static LinuxDesktop DetectDesktop()
    {
        var value = (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? string.Empty).ToLowerInvariant();
        if (value.Contains("gnome") || value.Contains("unity") || value.Contains("pantheon") || value.Contains("cinnamon"))
        {
            return LinuxDesktop.Gnome;
        }
        if (value.Contains("kde") || value.Contains("plasma"))
        {
            return LinuxDesktop.Kde;
        }
        if (value.Contains("xfce"))
        {
            return LinuxDesktop.Xfce;
        }
        return LinuxDesktop.Unknown;
    }

    private static string? Run(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(args[0])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var arg in args.Skip(1))
            {
                psi.ArgumentList.Add(arg);
            }
            using var process = Process.Start(psi);
            if (process is null)
            {
                return null;
            }
            var stdout = process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            return process.WaitForExit(10000) && process.ExitCode == 0 ? stdout : null;
        }
        catch
        {
            return null;
        }
    }
}
