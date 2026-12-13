using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Hitokoto.App.Views;
using Hitokoto.Core.Services;

namespace Hitokoto.App.ViewModels;

public partial class MainWindowViewModel(
    QuoteService quoteService,
    IDesktopIntegration desktopIntegration) : ViewModelBase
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

    public string ModeLabel => desktopIntegration.DisplayName;

    public void Attach(object window)
    {
        _window = window;
        ApplyDesktopMode(quoteService.Settings.DesktopMode
            ? DesktopMode.DesktopWidget
            : DesktopMode.AlwaysOnTop);
        RefreshDisplay(quoteService.LastSentence);
        StartTimer();
        _ = RefreshAsync();
    }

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
        var vm = new SettingsWindowViewModel(settings);
        var window = new SettingsWindow { DataContext = vm };
        vm.Saved += updated =>
        {
            quoteService.UpdateSettings(updated);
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
    private void Exit()
    {
        Environment.Exit(0);
    }
}
