namespace Hitokoto.Core.Abstractions;

public interface IDesktopIntegration
{
    string DisplayName { get; }
    bool IsSupported { get; }
    void Apply(object window, DesktopMode mode);

    /// <summary>
    /// Pushes the current sentence to a platform backend that renders separately
    /// (Wayland layer-shell helper). Default is a no-op for in-process windows.
    /// </summary>
    void SetContent(string text, string source, int fontSize, double opacity, int width, int height)
    {
    }
}
