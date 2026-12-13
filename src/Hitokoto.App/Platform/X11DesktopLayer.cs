using System.Runtime.InteropServices;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

/// <summary>
/// X11 desktop layer via EWMH hints. Sets _NET_WM_WINDOW_TYPE_DESKTOP plus
/// _NET_WM_STATE_BELOW / SKIP_TASKBAR / SKIP_PAGER / STICKY and lowers the window.
/// Works on native X11 sessions and under XWayland (where Mutter exposes the XID).
/// </summary>
internal static class X11DesktopLayer
{
    private const string LibX11 = "libX11.so.6";
    private const ulong XA_ATOM = 4;
    private const int PropModeReplace = 0;

    public static bool Apply(ulong xid, DesktopMode mode)
    {
        if (xid == 0)
        {
            return false;
        }

        IntPtr display;
        try
        {
            display = XOpenDisplay(null);
        }
        catch (Exception)
        {
            return false;
        }
        if (display == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var typeDesktop = Atom(display, "_NET_WM_WINDOW_TYPE_DESKTOP");
            var wmType = Atom(display, "_NET_WM_WINDOW_TYPE");
            var wmState = Atom(display, "_NET_WM_STATE");
            var below = Atom(display, "_NET_WM_STATE_BELOW");
            var above = Atom(display, "_NET_WM_STATE_ABOVE");
            var skipTaskbar = Atom(display, "_NET_WM_STATE_SKIP_TASKBAR");
            var skipPager = Atom(display, "_NET_WM_STATE_SKIP_PAGER");
            var sticky = Atom(display, "_NET_WM_STATE_STICKY");

            if (mode == DesktopMode.DesktopWidget)
            {
                SetAtoms(display, xid, wmType, XA_ATOM, new[] { typeDesktop });
                SetAtoms(display, xid, wmState, XA_ATOM,
                    new[] { below, skipTaskbar, skipPager, sticky });
                XLowerWindow(display, xid);
            }
            else
            {
                XDeleteProperty(display, xid, wmType);
                SetAtoms(display, xid, wmState, XA_ATOM, new[] { above });
                XRaiseWindow(display, xid);
            }

            XSync(display, 0);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            XCloseDisplay(display);
        }
    }

    private static ulong Atom(IntPtr display, string name) =>
        XInternAtom(display, name, 0);

    private static void SetAtoms(IntPtr display, ulong window, ulong property, ulong type, ulong[] values) =>
        XChangeProperty(display, window, property, type, 32, PropModeReplace, values, values.Length);

    [DllImport(LibX11)]
    private static extern IntPtr XOpenDisplay(string? name);

    [DllImport(LibX11)]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport(LibX11)]
    private static extern ulong XInternAtom(IntPtr display, string name, int onlyIfExists);

    [DllImport(LibX11)]
    private static extern int XChangeProperty(IntPtr display, ulong window, ulong property, ulong type,
        int format, int mode, ulong[] data, int elementCount);

    [DllImport(LibX11)]
    private static extern int XDeleteProperty(IntPtr display, ulong window, ulong property);

    [DllImport(LibX11)]
    private static extern int XLowerWindow(IntPtr display, ulong window);

    [DllImport(LibX11)]
    private static extern int XRaiseWindow(IntPtr display, ulong window);

    [DllImport(LibX11)]
    private static extern int XSync(IntPtr display, int discard);

    [DllImport(LibX11)]
    private static extern int XFlush(IntPtr display);
}
