using Lang = Hitokoto.Core.Localization.Language;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

/// <summary>
/// macOS desktop layer: put the NSWindow at the desktop window level (queried from
/// CoreGraphics instead of hard-coded) and give it a desktop-widget collection
/// behaviour so it survives Space switches and stays out of Cmd-Tab / window cycling.
/// The level offset (+1) keeps the sentence above the wallpaper but below desktop
/// icons; adjust to -1 if a future macOS changes icon ordering.
/// </summary>
public sealed class MacDesktopIntegration : IDesktopIntegration
{
    private const int CGDesktopWindowLevelKey = 2;
    private const long NSNormalWindowLevel = 0;
    private const ulong CanJoinAllSpaces = 1UL << 0;
    private const ulong Transient = 1UL << 2;
    private const ulong Stationary = 1UL << 4;
    private const ulong IgnoresCycle = 1UL << 6;

    private const string ObjC = "/usr/lib/libobjc.A.dylib";
    private const string CoreGraphics =
        "/System/Library/Frameworks/CoreGraphics.framework/Versions/A/CoreGraphics";

    public string DisplayName => Lang.Pick("macOS 桌面挂件", "macOS desktop widget");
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

        try
        {
            if (mode == DesktopMode.DesktopWidget)
            {
                var desktopLevel = (long)CGWindowLevelForKey(CGDesktopWindowLevelKey) + 1;
                objc_msgSend_long(handle, sel_registerName("setLevel:"), desktopLevel);
                objc_msgSend_ulong(handle, sel_registerName("setCollectionBehavior:"),
                    CanJoinAllSpaces | Transient | Stationary | IgnoresCycle);
                window.Topmost = false;
            }
            else
            {
                objc_msgSend_long(handle, sel_registerName("setLevel:"), NSNormalWindowLevel);
                window.Topmost = true;
            }
        }
        catch (Exception)
        {
            // Native interop is best-effort; Avalonia's own Topmost remains the fallback.
            window.Topmost = mode != DesktopMode.DesktopWidget;
        }
    }

    [DllImport(CoreGraphics)]
    private static extern int CGWindowLevelForKey(int key);

    [DllImport(ObjC)]
    private static extern IntPtr sel_registerName(string name);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_long(IntPtr receiver, IntPtr selector, long value);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern void objc_msgSend_ulong(IntPtr receiver, IntPtr selector, ulong value);
}
