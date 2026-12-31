using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

public sealed class NoopDesktopIntegration : IDesktopIntegration
{
    public string DisplayName => "普通窗口";
    public bool IsSupported => false;

    public void Apply(object window, DesktopMode mode)
    {
        if (window is Avalonia.Controls.Window w)
        {
            w.Topmost = mode != DesktopMode.DesktopWidget;
        }
    }
}
