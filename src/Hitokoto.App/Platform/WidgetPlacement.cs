using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Services;

namespace Hitokoto.App.Platform;

/// <summary>
/// Keeps the widget "hanging" at a stable point on the current work area and
/// guarantees it stays fully on screen. Every refresh, font change, mode change
/// and drag ends in a clamp against the screen's working area (taskbar excluded).
/// In TopDock mode the bar is registered as a Windows appbar: its geometry uses
/// the full screen bounds (the shell work area is already reduced by the bar)
/// and the shell-approved rectangle wins over the computed one.
/// </summary>
public sealed class WidgetPlacement : IDisposable
{
    private readonly Window _window;
    private WidgetAnchor _anchor = WidgetAnchor.TopCenter;
    private double _margin = 24;
    private bool _applying;
    private DesktopMode _mode = DesktopMode.DesktopWidget;
    private int _lastLength = 12;
    private double _lastFontSize = 28;

    public WidgetPlacement(Window window)
    {
        _window = window;
        _window.PositionChanged += OnPositionChanged;
    }

    public void SetMode(DesktopMode mode)
    {
        if (_mode == DesktopMode.TopDock && mode != DesktopMode.TopDock)
        {
            // Give the reserved strip back before reading the work area again.
            WindowsAppBar.Release();
        }
        _mode = mode;
        _anchor = mode == DesktopMode.TopDock ? WidgetAnchor.TopStretch : WidgetAnchor.TopCenter;
        _margin = mode == DesktopMode.TopDock ? 0 : 24;
        ApplyForContent(_lastLength, _lastFontSize);
    }

    /// <summary>Called after the sentence changes; resizes then re-anchors and clamps.</summary>
    public void ApplyForContent(int textLength, double fontSize)
    {
        _lastLength = Math.Max(textLength, 1);
        _lastFontSize = Math.Max(fontSize, 8);

        var area = Area();
        var width = _mode == DesktopMode.TopDock
            ? Math.Max(1, area.Width)
            : WidgetGeometry.FitWidth(area.Width, 0.56, 380, 760);
        // A taskbar-like dock has a fixed height: the shell work area it reserves
        // must not jump around every time the sentence gets longer.
        var height = _mode == DesktopMode.TopDock
            ? WidgetGeometry.DockHeight
            : WidgetGeometry.FitHeight(_lastLength, _lastFontSize, width, 96, 132,
                area.Height * 0.62);

        var desired = WidgetGeometry.FromAnchor(new WidgetRect(0, 0, width, height), area, _anchor, _margin);
        Apply(WidgetGeometry.Clamp(desired, area));
    }

    public void ClampToWorkArea() => Apply(WidgetGeometry.Clamp(Current(), Area()));

    public void Dispose()
    {
        _window.PositionChanged -= OnPositionChanged;
        WindowsAppBar.Release();
    }

    private void OnPositionChanged(object? sender, EventArgs e)
    {
        if (_applying || _mode == DesktopMode.TopDock)
        {
            return;
        }
        var area = Area();
        var clamped = WidgetGeometry.Clamp(Current(), area);
        if (Math.Abs(clamped.X - Current().X) > 1 || Math.Abs(clamped.Y - Current().Y) > 1)
        {
            Apply(clamped);
        }
        (_anchor, _margin) = WidgetGeometry.Snap(clamped, area);
        if (_anchor == WidgetAnchor.TopStretch)
        {
            _anchor = WidgetAnchor.TopCenter;
        }
    }

    private WidgetRect Current()
    {
        var scale = Scaling();
        return new WidgetRect(
            _window.Position.X / scale,
            _window.Position.Y / scale,
            _window.Width,
            _window.Height);
    }

    private void Apply(WidgetRect rect)
    {
        if (_applying)
        {
            return;
        }
        _applying = true;
        try
        {
            var scale = Scaling();
            if (_mode == DesktopMode.TopDock && WindowsAppBar.IsSupported)
            {
                var physical = new PixelRect(
                    (int)Math.Round(rect.X * scale),
                    (int)Math.Round(rect.Y * scale),
                    (int)Math.Round(rect.Width * scale),
                    (int)Math.Round(rect.Height * scale));
                if (WindowsAppBar.Reserve(_window, physical) is { } approved)
                {
                    rect = new WidgetRect(
                        approved.X / scale, approved.Y / scale,
                        approved.Width / scale, approved.Height / scale);
                }
            }

            _window.Width = rect.Width;
            _window.Height = rect.Height;
            _window.Position = new PixelPoint(
                (int)Math.Round(rect.X * scale),
                (int)Math.Round(rect.Y * scale));
        }
        finally
        {
            _applying = false;
        }
    }

    private double Scaling()
    {
        var screen = CurrentScreen();
        return screen is { Scaling: > 0 } s ? s.Scaling : 1;
    }

    private WidgetRect Area()
    {
        var screen = CurrentScreen();
        if (screen is null)
        {
            return new WidgetRect(0, 0, 1920, 1080);
        }
        var scale = screen.Scaling > 0 ? screen.Scaling : 1;
        var bounds = screen.Bounds;
        var boundsDip = new WidgetRect(bounds.X / scale, bounds.Y / scale,
            bounds.Width / scale, bounds.Height / scale);
        if (_mode == DesktopMode.TopDock)
        {
            // The appbar already shrank WorkingArea; using it here would push
            // the bar down by its own height on every refresh.
            return boundsDip;
        }

        // SPI_GETWORKAREA reflects the shell's live reservation right after an
        // appbar was added/removed, while Avalonia's Screens can stay cached.
        if (OperatingSystem.IsWindows() && WindowsAppBar.SystemWorkArea() is { } work)
        {
            var dip = new WidgetRect(work.X / scale, work.Y / scale,
                work.Width / scale, work.Height / scale);
            if (Math.Abs(dip.X - boundsDip.X) < 2 && Math.Abs(dip.Right - boundsDip.Right) < 2)
            {
                return dip;
            }
        }

        var area = screen.WorkingArea;
        return new WidgetRect(area.X / scale, area.Y / scale, area.Width / scale, area.Height / scale);
    }

    private Screen? CurrentScreen()
    {
        try
        {
            var screens = _window.Screens;
            return screens?.ScreenFromWindow(_window)
                   ?? screens?.Primary
                   ?? (screens?.All.Count > 0 ? screens.All[0] : null);
        }
        catch
        {
            return null;
        }
    }
}
