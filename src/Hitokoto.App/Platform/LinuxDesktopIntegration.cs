using Lang = Hitokoto.Core.Localization.Language;
using Avalonia.Controls;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

/// <summary>
/// Linux desktop layer with three backends and a guaranteed fallback:
///  - Wayland + wlroots/KWin/COSMIC: native layer-shell helper process (background layer)
///  - Wayland + GNOME/Mutter: bundled Shell extension over D-Bus (approximate below-state)
///  - X11 / XWayland: EWMH hints (_NET_WM_WINDOW_TYPE_DESKTOP + _NET_WM_STATE_BELOW)
/// Any backend failure degrades to a normal always-on-top window.
/// </summary>
public sealed class LinuxDesktopIntegration : IDesktopIntegration, IDisposable
{
    private WaylandLayerSurfaceClient? _helper;
    private ulong _xid;
    private bool _gnomeRegistered;
    private string _activeBackend = "未初始化";
    private string _content = string.Empty;
    private int _fontSize = 28;
    private double _opacity = 0.85;
    private int _width = 960;
    private int _height = 120;

    public string DisplayName => Lang.Pick($"Linux 桌面层 ({_activeBackend})", $"Linux desktop layer ({_activeBackend})");
    public bool IsSupported => OperatingSystem.IsLinux();

    private static bool IsWaylandSession =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ||
        string.Equals(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), "wayland",
            StringComparison.OrdinalIgnoreCase);

    private static bool IsGnome =>
        (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? string.Empty)
        .Split(':', StringSplitOptions.RemoveEmptyEntries)
        .Contains("GNOME", StringComparer.OrdinalIgnoreCase);

    public void Apply(object windowObject, DesktopMode mode)
    {
        if (!IsSupported || windowObject is not Window window)
        {
            return;
        }

        var handle = NativeWindowHandle.Get(window);
        if (handle != IntPtr.Zero)
        {
            _xid = (ulong)handle.ToInt64();
        }

        if (mode != DesktopMode.DesktopWidget)
        {
            StopHelper();
            UnregisterGnome();
            X11DesktopLayer.Apply(_xid, DesktopMode.AlwaysOnTop);
            window.Topmost = true;
            window.Show();
            _activeBackend = "普通置顶";
            return;
        }

        // Wayland compositors with layer-shell: render in a background surface.
        if (IsWaylandSession && !IsGnome)
        {
            _helper ??= WaylandLayerSurfaceClient.TryStart();
            if (_helper is { IsActive: true })
            {
                window.Topmost = false;
                window.Hide();
                PushContent();
                _helper.Show();
                _activeBackend = "layer-shell background";
                return;
            }
            _helper?.Dispose();
            _helper = null;
        }

        window.Topmost = false;
        window.Show();

        if (_xid != 0 && X11DesktopLayer.Apply(_xid, DesktopMode.DesktopWidget))
        {
            if (IsGnome)
            {
                _gnomeRegistered = GnomeShellDesktopLayer.Register(_xid);
                if (_gnomeRegistered)
                {
                    GnomeShellDesktopLayer.SetEnabled(true);
                }
                _activeBackend = _gnomeRegistered ? "GNOME 扩展 + XWayland" : "X11/XWayland EWMH";
            }
            else
            {
                _activeBackend = "X11 EWMH";
            }
            return;
        }

        // No usable backend: degrade instead of leaving the widget invisible.
        window.Topmost = true;
        _activeBackend = "降级：普通置顶";
    }

    public void SetContent(string text, string source, int fontSize, double opacity, int width, int height)
    {
        _content = string.IsNullOrWhiteSpace(source) ? text : $"{text}    —— {source}";
        _fontSize = fontSize;
        _opacity = opacity;
        _width = width;
        _height = height;
        PushContent();
    }

    private void PushContent()
    {
        if (_helper is { IsActive: true } && !string.IsNullOrWhiteSpace(_content))
        {
            _helper.SetContent(_content, _fontSize, _opacity, _width, _height);
        }
    }

    private void StopHelper()
    {
        if (_helper is null)
        {
            return;
        }
        _helper.Hide();
        _helper.Dispose();
        _helper = null;
    }

    private void UnregisterGnome()
    {
        if (!_gnomeRegistered)
        {
            return;
        }
        GnomeShellDesktopLayer.SetEnabled(false);
        GnomeShellDesktopLayer.Unregister(_xid);
        _gnomeRegistered = false;
    }

    public void Dispose()
    {
        StopHelper();
        UnregisterGnome();
    }
}
