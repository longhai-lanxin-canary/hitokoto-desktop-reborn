using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Hitokoto.App.Platform;

/// <summary>
/// Registers the top dock as a real Windows appbar (SHAppBarMessage, ABE_TOP).
/// The shell then reserves that strip out of every window's working area, so
/// maximized and snapped windows stop below the bar and can never cover it —
/// the same "wall" behaviour as the taskbar. Plain WS_EX_TOPMOST is not enough:
/// it only wins the Z order, it does not change where other windows are placed.
/// </summary>
public static class WindowsAppBar
{
    private const int ABM_NEW = 0x00000000;
    private const int ABM_REMOVE = 0x00000001;
    private const int ABM_QUERYPOS = 0x00000002;
    private const int ABM_SETPOS = 0x00000003;
    private const int ABE_TOP = 1;
    private const int ABN_POSCHANGED = 0x00000001;
    private const int SPI_GETWORKAREA = 0x0030;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint SWP_NOACTIVATE = 0x0010;
    private static readonly IntPtr HwndTopmost = new(-1);
    private static readonly IntPtr SubclassId = new(0x4849544F); // "HITO"

    private static readonly SubclassProc SubclassCallback = OnSubclass;
    private static IntPtr _hwnd;
    private static uint _callbackMessage;
    private static bool _registered;
    private static PixelRect? _lastRect;
    private static PixelRect? _approved;

    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>
    /// Reserves the given physical-pixel rectangle at the top of its screen and
    /// returns the rectangle the shell actually approved (QUERYPOS/SETPOS may
    /// nudge it when another appbar already occupies the edge).
    /// </summary>
    public static PixelRect? Reserve(Window window, PixelRect physical)
    {
        if (!IsSupported)
        {
            return null;
        }
        var hwnd = NativeWindowHandle.Get(window);
        if (hwnd == IntPtr.Zero || physical.Width <= 0 || physical.Height <= 0)
        {
            return null;
        }

        if (_hwnd != hwnd)
        {
            Release();
            _hwnd = hwnd;
            _callbackMessage = RegisterWindowMessage("HitokotoTopDockAppBar");
            if (_callbackMessage == 0)
            {
                _callbackMessage = 0x0400 + 0x00A0; // WM_USER based fallback
            }
            SetWindowSubclass(hwnd, SubclassCallback, SubclassId, IntPtr.Zero);
            var data = NewData();
            _registered = SHAppBarMessage(ABM_NEW, ref data) != UIntPtr.Zero;
        }

        if (!_registered)
        {
            return null;
        }
        if (_lastRect == physical && _approved is { } cached)
        {
            return cached;
        }
        _lastRect = physical;
        _approved = ApplyPos(physical);
        return _approved;
    }

    /// <summary>
    /// Current shell work area (physical pixels) for the primary screen. Unlike
    /// Avalonia's cached Screens.WorkingArea, this reflects appbar changes made
    /// a moment ago — needed right after adding/removing the dock reservation.
    /// </summary>
    public static WidgetRectLike? SystemWorkArea()
    {
        if (!IsSupported)
        {
            return null;
        }
        var rect = default(WinRect);
        if (!SystemParametersInfo(SPI_GETWORKAREA, 0, ref rect, 0) || rect.Right <= rect.Left)
        {
            return null;
        }
        return new WidgetRectLike(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    /// <summary>Gives the reserved strip back to the shell; safe to call repeatedly.</summary>
    public static void Release()
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }
        if (_registered)
        {
            var data = NewData();
            SHAppBarMessage(ABM_REMOVE, ref data);
        }
        RemoveWindowSubclass(_hwnd, SubclassCallback, SubclassId);
        _registered = false;
        _lastRect = null;
        _approved = null;
        _hwnd = IntPtr.Zero;
    }

    private static AppbarData NewData() => new()
    {
        cbSize = Marshal.SizeOf<AppbarData>(),
        hWnd = _hwnd,
        uCallbackMessage = (int)_callbackMessage,
        uEdge = ABE_TOP
    };

    private static PixelRect? ApplyPos(PixelRect physical)
    {
        var data = NewData();
        data.rc = new WinRect
        {
            Left = physical.X,
            Top = physical.Y,
            Right = physical.X + physical.Width,
            Bottom = physical.Y + physical.Height
        };

        // QUERYPOS lets the shell move us past any appbar already on that edge.
        SHAppBarMessage(ABM_QUERYPOS, ref data);
        data.rc.Bottom = data.rc.Top + physical.Height;
        data.rc.Left = physical.X;
        data.rc.Right = physical.X + physical.Width;
        SHAppBarMessage(ABM_SETPOS, ref data);

        var approved = new PixelRect(
            data.rc.Left, data.rc.Top,
            Math.Max(1, data.rc.Right - data.rc.Left),
            Math.Max(1, data.rc.Bottom - data.rc.Top));
        SetWindowPos(_hwnd, HwndTopmost, approved.X, approved.Y, approved.Width, approved.Height,
            SWP_SHOWWINDOW | SWP_NOACTIVATE);
        return approved;
    }

    /// <summary>
    /// Explorer broadcasts ABN_POSCHANGED when the taskbar moves, a monitor is
    /// added or another appbar changes. Re-assert our strip off the window proc
    /// so the working area never silently drifts back over the dock.
    /// </summary>
    private static IntPtr OnSubclass(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam,
        IntPtr id, IntPtr refData)
    {
        if (msg == _callbackMessage && wParam.ToInt64() == ABN_POSCHANGED
            && hwnd == _hwnd && _lastRect is { } rect)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_registered && _hwnd == hwnd && _lastRect is { } current)
                {
                    ApplyPos(current);
                }
            });
        }
        return DefSubclassProc(hwnd, msg, wParam, lParam);
    }

    public readonly record struct WidgetRectLike(int X, int Y, int Width, int Height);

    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppbarData
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uCallbackMessage;
        public int uEdge;
        public WinRect rc;
        public IntPtr lParam;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate IntPtr SubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam,
        IntPtr id, IntPtr refData);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern UIntPtr SHAppBarMessage(int message, ref AppbarData data);

    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint RegisterWindowMessage(string text);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true)]
    private static extern bool SystemParametersInfo(int action, int param, ref WinRect value, int winIni);

    [DllImport("comctl32.dll", ExactSpelling = true)]
    private static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, IntPtr id, IntPtr refData);

    [DllImport("comctl32.dll", ExactSpelling = true)]
    private static extern bool RemoveWindowSubclass(IntPtr hwnd, SubclassProc proc, IntPtr id);

    [DllImport("comctl32.dll", ExactSpelling = true)]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
}
