namespace Hitokoto.Core.Models;

public sealed class AppSettings
{
    public int IntervalSeconds { get; set; } = 30;
    public string Category { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = "https://v1.hitokoto.cn";
    public int FontSize { get; set; } = 28;
    public double Opacity { get; set; } = 0.85;
    public bool DesktopMode { get; set; } = true;
    public bool StartWithSystem { get; set; }
    public string Language { get; set; } = "zh-CN";
    public int WindowWidth { get; set; } = 960;
    public int WindowHeight { get; set; } = 96;
}
