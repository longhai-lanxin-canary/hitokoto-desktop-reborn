using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32;

namespace Hitokoto.App.Platform;

/// <summary>
/// Applies the "start with system" setting on each platform. Best-effort by
/// design: autostart is optional and must never prevent the app from starting.
/// </summary>
internal static class AutoStartService
{
    private const string RegistryValueName = "HitokotoDesktop";
    private const string LaunchAgentLabel = "com.hitokoto.desktop";

    public static void Apply(bool enabled)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                ApplyWindows(enabled);
            }
            else if (OperatingSystem.IsMacOS())
            {
                ApplyMac(enabled);
            }
            else if (OperatingSystem.IsLinux())
            {
                ApplyLinux(enabled);
            }
        }
        catch (Exception)
        {
            // Registry / filesystem / sandbox restrictions are non-fatal here.
        }
    }

    [SupportedOSPlatform("windows")]
    private static void ApplyWindows(bool enabled)
    {
        const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        using var key = Registry.CurrentUser.OpenSubKey(runKey, writable: true);
        if (key is null)
        {
            return;
        }
        if (enabled)
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exe))
            {
                key.SetValue(RegistryValueName, $"\"{exe}\"");
            }
        }
        else
        {
            key.DeleteValue(RegistryValueName, throwOnMissingValue: false);
        }
    }

    private static void ApplyMac(bool enabled)
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library", "LaunchAgents");
        var file = Path.Combine(directory, $"{LaunchAgentLabel}.plist");

        if (!enabled)
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
            return;
        }

        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }
        Directory.CreateDirectory(directory);
        var plist = $"""
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key><string>{LaunchAgentLabel}</string>
  <key>ProgramArguments</key>
  <array><string>{exe}</string></array>
  <key>RunAtLoad</key><true/>
  <key>KeepAlive</key><false/>
</dict>
</plist>
""";
        File.WriteAllText(file, plist, new UTF8Encoding(false));
    }

    private static void ApplyLinux(bool enabled)
    {
        // XDG_CONFIG_HOME (or ~/.config) + autostart is honoured by
        // GNOME, KDE Plasma, XFCE and most wlroots-based sessions.
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "autostart");
        var file = Path.Combine(directory, "hitokoto-desktop.desktop");

        if (!enabled)
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
            return;
        }

        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }
        Directory.CreateDirectory(directory);
        var desktop = $"""
[Desktop Entry]
Type=Application
Name=Hitokoto Desktop
Comment=Hitokoto desktop widget
Exec="{exe}"
Terminal=false
Categories=Utility;
X-GNOME-Autostart-enabled=true
""";
        File.WriteAllText(file, desktop, new UTF8Encoding(false));
    }
}
