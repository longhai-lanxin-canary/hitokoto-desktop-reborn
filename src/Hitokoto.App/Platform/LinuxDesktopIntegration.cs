using Avalonia.Controls;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

/// <summary>
/// Linux 桌面层：X11 走 WorkerW 等价逻辑（桌面窗口下方）；
/// Wayland 走 zwlr-layer-shell-v1（KDE/wlroots/COSMIC），GNOME 需要配套 Shell 扩展。
/// 当前版本提供接口与探测，真正的协议交互在后续平台包中实现。
/// </summary>
public sealed class LinuxDesktopIntegration : IDesktopIntegration
{
    public string DisplayName => IsWayland ? "Linux 桌面挂件 (Wayland)" : "Linux 桌面挂件 (X11)";
    public bool IsSupported => OperatingSystem.IsLinux();

    private static bool IsWayland =>
        string.Equals(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), "wayland", StringComparison.OrdinalIgnoreCase);

    public void Apply(object windowObject, DesktopMode mode)
    {
        if (!IsSupported || windowObject is not Window window)
        {
            return;
        }

        // 普通置顶模式在三端一致。
        window.Topmost = mode == DesktopMode.AlwaysOnTop;

        // 桌面挂件模式：
        // - X11: 通过 Xlib 设置 _NET_WM_WINDOW_TYPE_DESKTOP 并将窗口置于桌面层级；
        // - Wayland: 通过 zwlr_layer_shell_v1 创建 background layer surface；
        // - GNOME: 由于 Mutter 不支持 layer-shell，需要 platform/linux/gnome-extension 中的扩展配合。
        // 具体协议绑定将在平台实现包中补齐，此处保持行为可降级。
    }
}
