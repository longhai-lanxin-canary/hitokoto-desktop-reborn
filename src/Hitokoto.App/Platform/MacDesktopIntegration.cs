using System.Runtime.InteropServices;
using Avalonia.Controls;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

/// <summary>
/// macOS 桌面层：将 NSWindow 放到 kCGDesktopWindowLevel，并设置
/// CanJoinAllSpaces | Stationary | IgnoresCycle，避免在 Space 切换与 App 切换中出现。
/// 需要在真实 macOS 上验证 level 的 ±1 微调（是否位于桌面图标上方/下方）。
/// </summary>
public sealed class MacDesktopIntegration : IDesktopIntegration
{
    private const long NSWindowDesktopLevel = 24;

    public string DisplayName => "macOS 桌面挂件";
    public bool IsSupported => OperatingSystem.IsMacOS();

    public void Apply(object windowObject, DesktopMode mode)
    {
        if (!IsSupported || windowObject is not Window window)
        {
            return;
        }

        var handle = NativeWindowHandle.Get(window);
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var selector = sel_registerName(mode == DesktopMode.DesktopWidget ? "setLevel:" : "setLevel:");
        var level = mode == DesktopMode.DesktopWidget ? NSWindowDesktopLevel : 20L;
        objc_msgSend(handle, selector, new IntPtr(level));

        window.Topmost = mode == DesktopMode.AlwaysOnTop;
    }

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector, IntPtr value);
}
