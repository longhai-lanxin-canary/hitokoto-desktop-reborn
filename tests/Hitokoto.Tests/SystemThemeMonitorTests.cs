using Hitokoto.App.Platform;
using Xunit;

namespace Hitokoto.Tests;

public class SystemThemeMonitorTests
{
    [Fact]
    public void Sync_fires_only_when_system_theme_flips()
    {
        var dark = false;
        var notifications = new List<bool>();
        var monitor = new SystemThemeMonitor(() => dark, notifications.Add, initialDark: false);

        monitor.Sync();
        monitor.Sync();
        Assert.Empty(notifications);

        dark = true;
        monitor.Sync();
        monitor.Sync();
        Assert.Equal([true], notifications);
        Assert.True(monitor.IsDark);

        dark = false;
        monitor.Sync();
        Assert.Equal([true, false], notifications);
        Assert.False(monitor.IsDark);
    }

    [Fact]
    public void Reset_suppresses_notification_for_already_applied_theme()
    {
        var dark = true;
        var notifications = new List<bool>();
        var monitor = new SystemThemeMonitor(() => dark, notifications.Add, initialDark: false);
        // Display mode changes detect and apply the theme themselves.
        monitor.Reset(true);
        monitor.Sync();

        Assert.Empty(notifications);
        Assert.True(monitor.IsDark);
    }
}
