using System.Diagnostics;
using System.Globalization;

namespace Hitokoto.App.Platform;

/// <summary>
/// Talks to the bundled GNOME Shell extension over the session bus. Mutter has no
/// zwlr-layer-shell-v1, so the extension keeps the XWayland window at the bottom of
/// the stack (below ordinary windows, sticky, no taskbar entry). This is an
/// approximation of a true background layer, not an exact equivalent.
/// </summary>
internal static class GnomeShellDesktopLayer
{
    private const string Destination = "org.gnome.Shell";
    private const string ObjectPath = "/com/github/hitokoto/DesktopLayer";
    private const string Interface = "com.github.hitokoto.DesktopLayer";

    public static bool Register(ulong xid)
    {
        if (xid == 0)
        {
            return false;
        }
        return Call("Register", xid.ToString(CultureInfo.InvariantCulture));
    }

    public static bool Unregister(ulong xid) =>
        Call("Unregister", xid.ToString(CultureInfo.InvariantCulture));

    public static bool SetEnabled(bool enabled) =>
        Call("SetEnabled", enabled ? "true" : "false");

    private static bool Call(string method, string argument)
    {
        try
        {
            var info = new ProcessStartInfo("gdbus")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            info.ArgumentList.Add("call");
            info.ArgumentList.Add("--session");
            info.ArgumentList.Add("--dest");
            info.ArgumentList.Add(Destination);
            info.ArgumentList.Add("--object-path");
            info.ArgumentList.Add(ObjectPath);
            info.ArgumentList.Add("--method");
            info.ArgumentList.Add($"{Interface}.{method}");
            info.ArgumentList.Add(argument);

            using var process = Process.Start(info);
            if (process is null)
            {
                return false;
            }
            process.WaitForExit(1500);
            return process.HasExited && process.ExitCode == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
