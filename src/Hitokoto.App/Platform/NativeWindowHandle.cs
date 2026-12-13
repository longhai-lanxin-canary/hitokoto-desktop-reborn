using System.Reflection;
using Avalonia.Controls;

namespace Hitokoto.App.Platform;

internal static class NativeWindowHandle
{
    public static IntPtr Get(Window window)
    {
        var method = typeof(Window).GetMethod("TryGetPlatformHandle", BindingFlags.Instance | BindingFlags.Public);
        var handle = method?.Invoke(window, null);
        var property = handle?.GetType().GetProperty("Handle");
        return property?.GetValue(handle) is IntPtr ptr ? ptr : IntPtr.Zero;
    }
}
