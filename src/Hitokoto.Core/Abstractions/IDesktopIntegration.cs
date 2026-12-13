namespace Hitokoto.Core.Abstractions;

public interface IDesktopIntegration
{
    string DisplayName { get; }
    bool IsSupported { get; }
    void Apply(object window, DesktopMode mode);
}
