using Lang = Hitokoto.Core.Localization.Language;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

public sealed class NoopDesktopIntegration : IDesktopIntegration
{
    public string DisplayName => Lang.Pick("普通窗口", "Normal window");
    public bool IsSupported => false;

    public void Apply(object window, DesktopMode mode)
    {
        if (window is Avalonia.Controls.Window w)
        {
            w.Topmost = mode != DesktopMode.DesktopWidget;
        }
    }
}
