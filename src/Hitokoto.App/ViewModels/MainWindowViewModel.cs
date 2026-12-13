using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Hitokoto.App.Platform;
using Hitokoto.App.Views;
using Hitokoto.Core.Services;

namespace Hitokoto.App.ViewModels;

public partial class MainWindowViewModel(
    QuoteService quoteService,
    IDesktopIntegration desktopIntegration,
    UpdateChecker updateChecker) : ViewModelBase
{
    private DispatcherTimer? _timer;
    private object? _window;

    [ObservableProperty]
    private string sentenceText = string.Empty;

    [ObservableProperty]
    private string sourceText = string.Empty;

    [ObservableProperty]
    private string statusText = string.Empty;

    [ObservableProperty]
    private bool isFavorite;

    [ObservableProperty]
    private int fontSize = quoteService.Settings.FontSize;

    [ObservableProperty]
    private string updateStatusText = "尚未检查更新";

    [ObservableProperty]
    private string updateMenuText = "检查更新";

    public string ModeLabel => desktopIntegration.DisplayName;
    public string VersionText => $"版本 {updateChecker.CurrentVersion}";

    public void Attach(object window)
    {
        _window = window;
        RefreshDisplay(quoteService.LastSentence);
        StartTimer();
        _ = RefreshAsync();
    }

    /// <summary>
    /// Applies the saved desktop mode once the native window handle exists.
    /// Must be called after the window is opened, not during app initialization.
    /// </summary>
    public void ApplySavedDesktopMode() =>
        ApplyDesktopMode(quoteService.Settings.DesktopMode
            ? DesktopMode.DesktopWidget
            : DesktopMode.AlwaysOnTop);

    public void ApplyDesktopMode(DesktopMode mode)
    {
        if (_window is null)
        {
            return;
        }
        desktopIntegration.Apply(_window, mode);
        quoteService.Settings.DesktopMode = mode == DesktopMode.DesktopWidget;
    }

    private void StartTimer()
    {
        _timer?.Stop();
        var interval = Math.Max(5, quoteService.Settings.IntervalSeconds);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(interval) };
        _timer.Tick += (_, _) => _ = RefreshAsync();
        _timer.Start();
    }

    private void RefreshDisplay(Sentence sentence)
    {
        SentenceText = sentence.Text;
        SourceText = string.IsNullOrWhiteSpace(sentence.DisplaySource)
            ? string.Empty
            : $"—— {sentence.DisplaySource}";
        IsFavorite = quoteService.IsFavorite();
        PushContent();
    }

    private void PushContent()
    {
        var window = _window as Window;
        var settings = quoteService.Settings;
        desktopIntegration.SetContent(
            SentenceText,
            quoteService.LastSentence.DisplaySource,
            settings.FontSize,
            settings.Opacity,
            (int)(window?.Width ?? settings.WindowWidth),
            (int)(window?.Height ?? settings.WindowHeight));
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        StatusText = "更新中…";
        var sentence = await quoteService.RefreshAsync(CancellationToken.None);
        RefreshDisplay(sentence);
        StatusText = string.IsNullOrWhiteSpace(sentence.Text) ? "获取失败，显示缓存" : "已更新";
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        var text = $"{quoteService.LastSentence.Text}\n{quoteService.LastSentence.DisplaySource}";
        var clipboard = (_window as TopLevel)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetTextAsync(text);
        }
        StatusText = "已复制";
    }

    [RelayCommand]
    private void ToggleFavorite()
    {
        quoteService.ToggleFavorite();
        IsFavorite = quoteService.IsFavorite();
        StatusText = IsFavorite ? "已收藏" : "已取消收藏";
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var settings = quoteService.Settings;
        var vm = new SettingsWindowViewModel(settings, VersionText, UpdateStatusText);
        var window = new SettingsWindow { DataContext = vm };
        vm.Saved += updated =>
        {
            quoteService.UpdateSettings(updated);
            AutoStartService.Apply(updated.StartWithSystem);
            ApplyDesktopMode(updated.DesktopMode
                ? DesktopMode.DesktopWidget
                : DesktopMode.AlwaysOnTop);
            FontSize = updated.FontSize;
            PushContent();
            StartTimer();
            window.Close();
        };
        window.Show();
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        UpdateMenuText = "检查更新中…";
        var result = await updateChecker.CheckAsync();
        if (result.IsUpdateAvailable)
        {
            UpdateStatusText = $"发现新版本 {result.LatestVersion}";
            UpdateMenuText = $"新版本 {result.LatestVersion}";
        }
        else if (result.LatestVersion is null)
        {
            UpdateStatusText = "无法检查更新（离线或超时）";
            UpdateMenuText = "检查更新";
        }
        else
        {
            UpdateStatusText = $"已是最新版本 {result.LatestVersion}";
            UpdateMenuText = "检查更新";
        }
        StatusText = UpdateStatusText;
    }

    [RelayCommand]
    private void OpenReleases()
    {
        try
        {
            Process.Start(new ProcessStartInfo(updateChecker.ReleasesUrl) { UseShellExecute = true });
        }
        catch (Exception)
        {
            StatusText = "无法打开下载页";
        }
    }

    [RelayCommand]
    private void Exit()
    {
        Environment.Exit(0);
    }
}
