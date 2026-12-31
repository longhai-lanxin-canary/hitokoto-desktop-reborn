using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Media;
using Hitokoto.App.Views;

namespace Hitokoto.App.Platform;

/// <summary>
/// Windows 11 system backdrop (Mica) for the top-dock mode. Avalonia 11.3 already
/// maps WindowTransparencyLevel.Mica onto DWM; this helper pins the DWM attributes
/// explicitly (backdrop type, immersive dark mode, corner preference) so the bar
/// matches the native shell instead of a painted imitation.
/// Other platforms fall back to a soft translucent surface in the view model.
/// </summary>
public static class SystemBackdrop
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMSDT_NONE = 1;
    private const int DWMSDT_MAINWINDOW = 2; // Mica
    private const int DWMWCP_DONOTROUND = 1;

    public static bool IsSupported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);

    /// <summary>
    /// Mica's tint follows the Windows app theme, not Avalonia's theme variant
    /// (RequestedThemeVariant=Default can resolve differently). Read the shell
    /// preference so the dock text always contrasts with the system backdrop.
    /// </summary>
    public static bool IsSystemLightTheme()
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                if (key?.GetValue("AppsUseLightTheme") is int value)
                {
                    return value != 0;
                }
            }
            catch
            {
                // Fall through to the Avalonia theme.
            }
        }
        try
        {
            return Avalonia.Application.Current?.ActualThemeVariant != Avalonia.Styling.ThemeVariant.Dark;
        }
        catch
        {
            return true;
        }
    }

    /// <summary>Returns whether the native Mica backdrop was actually enabled.</summary>
    public static bool Apply(object window, bool enable, bool darkTheme)
    {
        if (!IsSupported || window is not MainWindow mainWindow)
        {
            return false;
        }
        var hwnd = NativeWindowHandle.Get(mainWindow);
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        var backdrop = enable ? DWMSDT_MAINWINDOW : DWMSDT_NONE;
        var hr = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
        if (!enable)
        {
            // A layered/transparent window cannot host DWM Mica; go back to the
            // transparent hint used by the hanging card.
            mainWindow.TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
            return hr == 0;
        }

        // Avalonia's Win32 backend applies Mica through DWM and drops the layered
        // window mode. Setting the hint explicitly also covers runtime mode switches
        // where the initial binding was created for a transparent widget.
        mainWindow.TransparencyLevelHint =
        [
            WindowTransparencyLevel.Mica,
            WindowTransparencyLevel.AcrylicBlur,
            WindowTransparencyLevel.Transparent
        ];
        mainWindow.Background = Brushes.Transparent;

        var dark = darkTheme ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        // A docked bar must read as a straight rectangular strip like the
        // taskbar, not a floating rounded card; DWM rounds undecorated windows
        // by default on Windows 11.
        var corner = DWMWCP_DONOTROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
        return hr == 0;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
