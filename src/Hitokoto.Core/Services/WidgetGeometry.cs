namespace Hitokoto.Core.Services;

/// <summary>Device-independent rectangle used for widget placement.</summary>
public readonly record struct WidgetRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;
}

/// <summary>Where the widget hangs relative to the current work area.</summary>
public enum WidgetAnchor
{
    TopCenter,
    TopStretch,
    TopLeft,
    TopRight,
    BottomCenter,
    BottomLeft,
    BottomRight,
    Center
}

/// <summary>
/// Pure geometry for the hanging widget. Deliberately framework-free so the
/// "never leaves the screen" contract can be unit tested without a UI thread.
/// </summary>
public static class WidgetGeometry
{
    /// <summary>
    /// Fixed height of the top dock (DIP). The shell reserves exactly this strip
    /// from every window's working area, so it must not depend on sentence length.
    /// </summary>
    public const double DockHeight = 52;

    /// <summary>
    /// Fixed height of the slim wallpaper-mode action strip (DIP). The system
    /// wallpaper carries the poster, so this strip never grows with sentence length.
    /// </summary>
    public const double OverlayHeight = 48;

    /// <summary>
    /// Height of the visible edge strip left on screen while the top dock is
    /// auto-hidden. The pointer only needs to touch this strip to slide the dock out.
    /// </summary>
    public const double DockRevealStrip = 4;

    /// <summary>
    /// Rectangle of the top dock inside the (unreserved) work area. When hidden
    /// the bar sits above the edge so only <see cref="DockRevealStrip"/> pixels
    /// remain visible; when shown it covers the top strip of the work area.
    /// </summary>
    public static WidgetRect Dock(WidgetRect area, bool hidden)
    {
        var height = DockHeight;
        var y = hidden ? area.Y - height + DockRevealStrip : area.Y;
        return new WidgetRect(area.X, y, Math.Max(1, area.Width), height);
    }

    /// <summary>
    /// Shrinks an oversized rectangle and then slides it back into the work area.
    /// This is the boundary check that runs after every content change.
    /// </summary>
    public static WidgetRect Clamp(WidgetRect desired, WidgetRect area)
    {
        var width = Math.Min(Math.Max(desired.Width, 1), Math.Max(area.Width, 1));
        var height = Math.Min(Math.Max(desired.Height, 1), Math.Max(area.Height, 1));
        var minX = area.X;
        var maxX = Math.Max(area.X, area.Right - width);
        var minY = area.Y;
        var maxY = Math.Max(area.Y, area.Bottom - height);
        return new WidgetRect(
            Math.Clamp(desired.X, minX, maxX),
            Math.Clamp(desired.Y, minY, maxY),
            width,
            height);
    }

    /// <summary>Positions a rectangle of the given size at an anchor.</summary>
    public static WidgetRect FromAnchor(WidgetRect size, WidgetRect area, WidgetAnchor anchor, double margin)
    {
        var m = Math.Clamp(margin, 0, Math.Min(64, area.Height / 4));
        var w = size.Width;
        var h = size.Height;
        var centerX = area.X + (area.Width - w) / 2;
        return anchor switch
        {
            WidgetAnchor.TopStretch => new WidgetRect(area.X + m, area.Y, Math.Max(1, area.Width - 2 * m), h),
            WidgetAnchor.TopLeft => new WidgetRect(area.X + m, area.Y + m, w, h),
            WidgetAnchor.TopRight => new WidgetRect(area.Right - w - m, area.Y + m, w, h),
            WidgetAnchor.BottomCenter => new WidgetRect(centerX, area.Bottom - h - m, w, h),
            WidgetAnchor.BottomLeft => new WidgetRect(area.X + m, area.Bottom - h - m, w, h),
            WidgetAnchor.BottomRight => new WidgetRect(area.Right - w - m, area.Bottom - h - m, w, h),
            WidgetAnchor.Center => new WidgetRect(centerX, area.Y + (area.Height - h) / 2, w, h),
            _ => new WidgetRect(centerX, area.Y + m, w, h)
        };
    }

    /// <summary>
    /// Width for the hanging card. Stays stable while sentences change so a
    /// refresh only ever adjusts height, never makes the card dance sideways.
    /// </summary>
    public static double FitWidth(double areaWidth, double fraction = 0.78, double min = 420, double max = 900) =>
        Math.Clamp(areaWidth * fraction, Math.Min(min, areaWidth), Math.Min(max, areaWidth));

    /// <summary>Height needed for wrapped CJK text plus the status/source/action chrome.</summary>
    public static double FitHeight(int textLength, double fontSize, double width, double chrome, double min, double max)
    {
        var charWidth = Math.Max(fontSize, 8) * 1.02;
        var usable = Math.Max(width - 48, charWidth * 4);
        var perLine = Math.Max(4, usable / charWidth);
        var lines = Math.Max(1, Math.Ceiling(Math.Max(textLength, 1) / perLine));
        return Math.Clamp(lines * fontSize * 1.42 + chrome, min, Math.Max(min, max));
    }

    /// <summary>
    /// After a user drag, snap to the nearest edge/center so later size changes
    /// keep the same hanging point instead of pushing the card off screen.
    /// </summary>
    public static (WidgetAnchor Anchor, double Margin) Snap(WidgetRect rect, WidgetRect area)
    {
        var dxLeft = Math.Abs(rect.X - area.X);
        var dxRight = Math.Abs(area.Right - rect.Right);
        var dxCenter = Math.Abs(rect.CenterX - (area.X + area.Width / 2));
        var horizontal = dxCenter <= Math.Min(dxLeft, dxRight)
            ? "center"
            : dxLeft <= dxRight ? "left" : "right";

        var dyTop = Math.Abs(rect.Y - area.Y);
        var dyBottom = Math.Abs(area.Bottom - rect.Bottom);
        var vertical = dyTop <= dyBottom ? "top" : "bottom";
        var margin = Math.Clamp(vertical == "top" ? dyTop : dyBottom, 0, 64);

        var anchor = (vertical, horizontal) switch
        {
            ("top", "center") => WidgetAnchor.TopCenter,
            ("top", "left") => WidgetAnchor.TopLeft,
            ("top", "right") => WidgetAnchor.TopRight,
            ("bottom", "center") => WidgetAnchor.BottomCenter,
            ("bottom", "left") => WidgetAnchor.BottomLeft,
            ("bottom", "right") => WidgetAnchor.BottomRight,
            _ => WidgetAnchor.TopCenter
        };
        return (anchor, margin);
    }
}
