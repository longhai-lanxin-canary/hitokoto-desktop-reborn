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
    private WidgetPlacement? _placement;
    private bool _micaActive;
    private bool _darkTheme;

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
    [NotifyPropertyChangedFor(nameof(ShowActionsBar))]
    private bool showActions;

    /// <summary>
    /// Hanging mode paints a translucent card; dock mode lets the native Mica
    /// backdrop show through, with an opaque fallback where Mica is unavailable.
    /// </summary>
    public IBrush WidgetBackground
    {
        get
        {
            if (IsDockMode)
            {
                return _micaActive
                    ? Brushes.Transparent
                    : new SolidColorBrush(_darkTheme
                        ? Color.FromArgb(232, 28, 32, 42)
                        : Color.FromArgb(232, 244, 247, 252));
            }
            var alpha = (int)(quoteService.Settings.Opacity * 160) + (ShowActions ? 0x60 : 0);
            return new SolidColorBrush(Color.FromArgb((byte)Math.Min(255, alpha), 0, 0, 0));
        }
    }

    public bool IsDockMode => quoteService.Settings.Mode == DesktopMode.TopDock;
    public bool IsHanging => !IsDockMode;

    // A native-looking dock bar stays one compact line: no hover button row and
    // no secondary source/hint lines that would overflow its fixed height.
    public bool ShowActionsBar => ShowActions && !IsDockMode;
    public bool ShowSourceLine => !IsDockMode;
    public CornerRadius CardCornerRadius => IsDockMode ? new CornerRadius(0) : new CornerRadius(10);

    /// <summary>
    /// The dock reserves a fixed-height strip like the taskbar, so its own layout
    /// is one trimmed line: status | sentence | author, with no growing rows.
    /// </summary>
    public Thickness DockPadding => new(20, 3);

    /// <summary>
    /// A 1px rectangular outline turns the Mica strip into a taskbar-like bar
    /// with a hard edge: the bottom line is the divider against other windows.
    /// </summary>
    public Thickness DockBorderThickness => new(1);

    public IBrush DockBorderBrush => new SolidColorBrush(_darkTheme
        ? Color.FromArgb(0x99, 0x8C, 0x98, 0xAD)
        : Color.FromArgb(0x99, 0x6B, 0x76, 0x8A));

    public IReadOnlyList<WindowTransparencyLevel> RequestedTransparency =>
        IsDockMode && SystemBackdrop.IsSupported
            ? [WindowTransparencyLevel.Mica, WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.Transparent]
            : [WindowTransparencyLevel.Transparent];

    public FontFamily SentenceFontFamily => FontCatalog.Find(quoteService.Settings).Family;

    public IBrush SentenceForeground => IsDockMode
        ? new SolidColorBrush(_darkTheme ? Color.FromRgb(0xF5, 0xF7, 0xFB) : Color.FromRgb(0x14, 0x18, 0x21))
        : Brushes.White;

    public IBrush SubtleForeground => IsDockMode
        ? new SolidColorBrush(_darkTheme ? Color.FromRgb(0xC6, 0xCD, 0xD8) : Color.FromRgb(0x45, 0x4D, 0x5C))
        : new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF));

    public IBrush HintForeground => IsDockMode
        ? SubtleForeground
        : new SolidColorBrush(Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF));

    public IBrush ActionButtonForeground => IsDockMode ? SentenceForeground : Brushes.White;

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
    /// The platform handle (HWND / XID / NSWindow) and the screen list are only
    /// reliable once the window is opened; placement, desktop layer and Mica all
    /// have to be applied here.
    /// </summary>
    public void OnWindowOpened()
    {
        if (_window is Window window)
        {
            _placement = new WidgetPlacement(window);
        }
        ApplyDisplayMode(quoteService.Settings.Mode);
        _placement?.ClampToWorkArea();
    }

    public void ApplyDisplayMode(DesktopMode mode)
    {
        if (_window is null)
        {
            return;
        }
        desktopIntegration.Apply(_window, mode);
        quoteService.Settings.Mode = mode;
        quoteService.Settings.DesktopMode = mode == DesktopMode.DesktopWidget;
        _darkTheme = DetectDarkTheme();
        _micaActive = SystemBackdrop.Apply(_window, mode == DesktopMode.TopDock, _darkTheme);
        _placement?.SetMode(mode);
        RefreshDisplay(quoteService.LastSentence);
        NotifyVisualChanges();
    }

    /// <summary>Release the shell work-area reservation before the process exits.</summary>
    public void Shutdown() => _placement?.Dispose();

    private static bool DetectDarkTheme() => !SystemBackdrop.IsSystemLightTheme();

    private void NotifyVisualChanges()
    {
        foreach (var name in new[]
        {
            nameof(IsDockMode), nameof(IsHanging), nameof(ShowActionsBar),
            nameof(ShowSourceLine), nameof(CardCornerRadius), nameof(DockBorderBrush),
            nameof(RequestedTransparency), nameof(WidgetBackground),
            nameof(SentenceForeground), nameof(SubtleForeground),
            nameof(HintForeground), nameof(ActionButtonForeground),
            nameof(SentenceFontFamily)
        })
        {
            OnPropertyChanged(name);
        }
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
        // max_length can return sentences far longer than the API's 30-char default.
        // Shrink the font for long text, then let placement resize + clamp the card.
        var length = sentence.Text.Length;
        var baseSize = length > 90 ? 18 : length > 55 ? 22 : quoteService.Settings.FontSize;
        FontSize = IsDockMode ? Math.Min(baseSize, 22) : baseSize;
        IsFavorite = quoteService.IsFavorite();
        PushContent();
        _placement?.ApplyForContent(length, FontSize);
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
        var vm = new SettingsWindowViewModel(settings, VersionText, UpdateStatusText).Init();
        var window = new SettingsWindow { DataContext = vm };
        vm.Saved += updated =>
        {
            quoteService.UpdateSettings(updated);
            AutoStartService.Apply(updated.StartWithSystem);
            ApplyDisplayMode(updated.Mode);
            _placement?.ClampToWorkArea();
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
