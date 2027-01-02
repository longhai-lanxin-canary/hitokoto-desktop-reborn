namespace Hitokoto.App.Platform;

/// <summary>
/// Detects runtime dark/light system theme transitions without polling the view
/// layer directly. Kept independent of Avalonia/win32 so the transition logic
/// (only notify on an actual change) can be unit-tested.
/// </summary>
public sealed class SystemThemeMonitor
{
    private readonly Func<bool> _isDark;
    private readonly Action<bool> _onChanged;
    private bool _lastDark;

    public SystemThemeMonitor(Func<bool> isDark, Action<bool> onChanged, bool initialDark)
    {
        _isDark = isDark;
        _onChanged = onChanged;
        _lastDark = initialDark;
    }

    public bool IsDark => _lastDark;

    /// <summary>Update the cached value without firing a change notification.</summary>
    public void Reset(bool dark) => _lastDark = dark;

    /// <summary>Check the OS preference once; invoke the callback only when it flipped.</summary>
    public void Sync()
    {
        var dark = _isDark();
        if (dark == _lastDark)
        {
            return;
        }
        _lastDark = dark;
        _onChanged(dark);
    }
}
