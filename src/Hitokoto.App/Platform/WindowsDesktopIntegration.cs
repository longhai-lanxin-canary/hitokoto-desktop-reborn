using Lang = Hitokoto.Core.Localization.Language;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

public sealed class WindowsDesktopIntegration : IDesktopIntegration
{
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    private IntPtr _workerW;

    public string DisplayName => Lang.Pick("Windows 桌面挂件", "Windows desktop widget");
    public bool IsSupported => OperatingSystem.IsWindows();

    public void Apply(object windowObject, DesktopMode mode)
    {
        if (!IsSupported || windowObject is not Window window)
        {
            return;
        }

        var hwnd = NativeWindowHandle.Get(window);
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        // TopDock is a normal (topmost) window with a system backdrop; only
        // DesktopWidget gets reparented into the wallpaper layer.
        if (mode == DesktopMode.DesktopWidget)
        {
            _workerW = FindWorkerW();
            if (_workerW != IntPtr.Zero)
            {
                SetParent(hwnd, _workerW);
                SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_TOOLWINDOW));
            }
            window.Topmost = false;
        }
        else
        {
            SetParent(hwnd, IntPtr.Zero);
            // Keep WS_EX_TOOLWINDOW (declared by ShowInTaskbar=False): an appbar
            // must not show up in the taskbar / Alt-Tab list as a normal app.
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_TOOLWINDOW));
            window.Topmost = true;
        }
    }

    private static IntPtr FindWorkerW()
    {
        var progman = FindWindow("Progman", "Program Manager");
        if (progman == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, SMTO_ABORTIFHUNG, 1000, out _);

        // Windows 11 keeps the desktop-layer WorkerW as a *child* of Progman
        // (alongside SHELLDLL_DefView / SysListView32), not as a top-level window.
        var after = IntPtr.Zero;
        while (true)
        {
            var child = FindWindowEx(progman, after, "WorkerW", null);
            if (child == IntPtr.Zero)
            {
                break;
            }
            if (GetWindowRect(child, out var rect)
                && rect.Right - rect.Left >= 800
                && rect.Bottom - rect.Top >= 600)
            {
                return child;
            }
            after = child;
        }

        // Classic Windows 10 layout: find the top level owning SHELLDLL_DefView,
        // then take the next top-level WorkerW in the Z order.
        var result = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            var defView = FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defView != IntPtr.Zero)
            {
                result = FindWindowEx(IntPtr.Zero, hwnd, "WorkerW", null);
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string? windowName);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

    [DllImport("user32.dll")]
    private static extern IntPtr SetParent(IntPtr child, IntPtr parent);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
}
