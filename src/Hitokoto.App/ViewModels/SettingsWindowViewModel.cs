using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.Core.Models;

namespace Hitokoto.App.ViewModels;

public partial class SettingsWindowViewModel(AppSettings current) : ViewModelBase
{
    public event Action<AppSettings>? Saved;

    [ObservableProperty]
    private int intervalSeconds = current.IntervalSeconds;

    [ObservableProperty]
    private string category = current.Category;

    [ObservableProperty]
    private string apiBaseUrl = current.ApiBaseUrl;

    [ObservableProperty]
    private int fontSize = current.FontSize;

    [ObservableProperty]
    private double opacity = current.Opacity;

    [ObservableProperty]
    private bool desktopMode = current.DesktopMode;

    [ObservableProperty]
    private bool startWithSystem = current.StartWithSystem;

    [ObservableProperty]
    private string language = current.Language;

    [RelayCommand]
    private void Save()
    {
        Saved?.Invoke(new AppSettings
        {
            IntervalSeconds = Math.Max(5, IntervalSeconds),
            Category = Category,
            ApiBaseUrl = string.IsNullOrWhiteSpace(ApiBaseUrl) ? "https://v1.hitokoto.cn" : ApiBaseUrl,
            FontSize = Math.Clamp(FontSize, 12, 72),
            Opacity = Math.Clamp(Opacity, 0.1, 1.0),
            DesktopMode = DesktopMode,
            StartWithSystem = StartWithSystem,
            Language = Language
        });
    }
}
