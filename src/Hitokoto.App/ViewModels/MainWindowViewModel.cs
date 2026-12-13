using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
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
    private DispatcherTimer? _statusTimer;
    private object? _window;

    [ObservableProperty]
    private string sentenceText = string.Empty;

    [ObservableProperty]
    private string sourceText = string.Empty;

    [ObservableProperty]
    private string statusText = string.Empty;

    [ObservableProperty]
    private string categoryText = string.Empty;

    [ObservableProperty]
    private bool isFavorite;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WidgetBackground))]
    private bool showActions;

    /// <summary>
    /// The opacity setting now actually drives the widget background; hovering
    /// deepens it so the action bar stays legible over busy wallpapers/windows.
    /// </summary>
    public IBrush WidgetBackground
    {
        get
        {
            var alpha = (int)(quoteService.Settings.Opacity * 160) + (ShowActions ? 0x60 : 0);
            return new SolidColorBrush(Color.FromArgb((byte)Math.Min(255, alpha), 0, 0, 0));
        }
    }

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

    private void SetStatus(string message, bool autoClear = false)
    {
        StatusText = message;
        _statusTimer?.Stop();
        if (!autoClear)
        {
            return;
        }
        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer?.Stop();
            StatusText = string.Empty;
        };
        _statusTimer.Start();
    }

    private void RefreshDisplay(Sentence sentence)
    {
        SentenceText = sentence.Text;
        SourceText = string.IsNullOrWhiteSpace(sentence.DisplaySource)
            ? string.Empty
            : $"—— {sentence.DisplaySource}";
        CategoryText = string.IsNullOrWhiteSpace(sentence.Type) ? string.Empty : sentence.CategoryName;
        // max_length can now return sentences far longer than the API's 30-char
        // default. Shrink the font for long text so it wraps instead of clipping.
        var length = sentence.Text.Length;
        FontSize = length > 90 ? 18 : length > 55 ? 22 : quoteService.Settings.FontSize;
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
            FontSize,
            settings.Opacity,
            (int)(window?.Width ?? settings.WindowWidth),
            (int)(window?.Height ?? settings.WindowHeight));
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        SetStatus("更新中…");
        var result = await quoteService.RefreshAsync(CancellationToken.None);
        RefreshDisplay(result.Sentence);
        SetStatus(result.Message, result.Outcome is RefreshOutcome.Updated or RefreshOutcome.Duplicate);
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        var text = $"{quoteService.LastSentence.Text}\n{quoteService.LastSentence.DisplaySource}";
        await CopyTextAsync(text);
        SetStatus("已复制", true);
    }

    private async Task CopyTextAsync(string text)
    {
        var clipboard = (_window as TopLevel)?.Clipboard;
        if (clipboard is not null)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    [RelayCommand]
    private void ToggleFavorite()
    {
        quoteService.ToggleFavorite();
        IsFavorite = quoteService.IsFavorite();
        SetStatus(IsFavorite ? "已收藏" : "已取消收藏", true);
    }

    /// <summary>The official docs ask clients to link back via the sentence uuid.</summary>
    [RelayCommand]
    private void OpenPermalink()
    {
        try
        {
            Process.Start(new ProcessStartInfo(quoteService.LastSentence.Permalink) { UseShellExecute = true });
        }
        catch (Exception)
        {
            SetStatus("无法打开浏览器");
        }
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
            RefreshDisplay(quoteService.LastSentence);
            OnPropertyChanged(nameof(WidgetBackground));
            StartTimer();
            window.Close();
            _ = RefreshAsync();
        };
        window.Show();
    }

    [RelayCommand]
    private void OpenHistory()
    {
        var vm = new HistoryWindowViewModel(
            quoteService.GetHistory,
            ShowFromHistory,
            CopyTextAsync,
            OpenUrl);
        vm.Initialize();
        new HistoryWindow { DataContext = vm }.Show();
    }

    private void ShowFromHistory(HistoryEntry entry)
    {
        quoteService.Recall(entry);
        RefreshDisplay(quoteService.LastSentence);
        SetStatus("已回显历史句子（未重新取句）", true);
    }

    private void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception)
        {
            SetStatus("无法打开链接");
        }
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
            SetStatus("无法打开下载页");
        }
    }

    [RelayCommand]
    private void Exit()
    {
        Environment.Exit(0);
    }
}
