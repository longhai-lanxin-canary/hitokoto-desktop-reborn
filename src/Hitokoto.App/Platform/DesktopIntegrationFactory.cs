using Hitokoto.Core.Abstractions;

namespace Hitokoto.App.Platform;

public static class DesktopIntegrationFactory
{
    public static IDesktopIntegration Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsDesktopIntegration();
        }
        if (OperatingSystem.IsMacOS())
        {
            return new MacDesktopIntegration();
        }
        if (OperatingSystem.IsLinux())
        {
            return new LinuxDesktopIntegration();
        }
        return new NoopDesktopIntegration();
    }
}
