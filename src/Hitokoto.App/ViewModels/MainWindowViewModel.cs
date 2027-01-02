using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.App.Localization;
using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;
using Hitokoto.App.Platform;
using Hitokoto.App.Views;
using Hitokoto.Core.Services;
using CoreLang = Hitokoto.Core.Localization.Language;

namespace Hitokoto.App.ViewModels;

public partial class MainWindowViewModel(
    QuoteService quoteService,
    IDesktopIntegration desktopIntegration,
    UpdateChecker updateChecker,
    WallpaperService wallpaperService) : ViewModelBase
{
    private const int DockRevealHoldMilliseconds = 2200;
    private const int DockHideDelayMilliseconds = 650;

    private DispatcherTimer? _timer;
    private DispatcherTimer? _statusTimer;
    private DispatcherTimer? _dockHideTimer;
    private DispatcherTimer? _themeTimer;
    private SystemThemeMonitor? _themeMonitor;
    private object? _window;
    private WidgetPlacement? _placement;
    private bool _micaActive;
    private bool _darkTheme;
    private bool _pointerOver;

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
            if (IsWallpaperOverlay)
            {
                var overlayAlpha = (byte)(ShowActions ? 0xCC : 0x66);
                return new SolidColorBrush(Color.FromArgb(overlayAlpha, 0, 0, 0));
            }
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
    public bool IsWallpaperOverlay => quoteService.Settings.Mode == DesktopMode.WallpaperOverlay;
    public bool IsHanging => !IsDockMode && !IsWallpaperOverlay;

    // Dock and wallpaper-overlay modes keep their chrome compact: the dock shows
    // one line, the overlay shows only the action strip (the poster is the wallpaper).
    public bool ShowActionsBar => ShowActions && IsHanging;
    public bool ShowSourceLine => IsHanging;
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
    private string updateStatusText = UiText.Instance.UpdateNotChecked;

    [ObservableProperty]
    private string updateMenuText = UiText.Instance.UpdateCheck;

    public string ModeLabel => desktopIntegration.DisplayName;
    public string WallpaperBackendText => wallpaperService.IsBackendSupported
        ? wallpaperService.BackendName
        : UiText.Instance.WallpaperBackendUnsupported;
    public string VersionText => UiText.Instance.Version(updateChecker.CurrentVersion);

    public void Attach(object window)
    {
        _window = window;
        _themeMonitor = new SystemThemeMonitor(DetectDarkTheme, OnSystemThemeChanged, _darkTheme);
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
        StartThemeWatcher();
        if (quoteService.Settings.WallpaperEnabled)
        {
            _ = ApplyWallpaperIfNeeded();
        }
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
        _themeMonitor?.Reset(_darkTheme);
        _micaActive = SystemBackdrop.Apply(_window, mode == DesktopMode.TopDock, _darkTheme);
        _placement?.SetMode(mode, quoteService.Settings.DockAutoHide);
        RefreshDisplay(quoteService.LastSentence);
        NotifyVisualChanges();
        RestartDockAutoHide();
    }

    /// <summary>Called when Avalonia reports an OS theme variant change.</summary>
    public void RefreshSystemTheme() => _themeMonitor?.Sync();

    /// <summary>
    /// Windows does not flip DWMWA_USE_IMMERSIVE_DARK_MODE automatically when the
    /// user switches system light/dark mode, and the brush bindings are computed
    /// from _darkTheme at startup. Watch the OS preference during the app's
    /// lifetime so Mica and all text colours follow the system immediately.
    /// </summary>
    private void StartThemeWatcher()
    {
        _themeTimer?.Stop();
        _themeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _themeTimer.Tick += (_, _) => _themeMonitor?.Sync();
        _themeTimer.Start();
    }

    private void OnSystemThemeChanged(bool dark)
    {
        _darkTheme = dark;
        if (_window is not null && IsDockMode)
        {
            SystemBackdrop.Apply(_window, true, dark);
        }
        NotifyVisualChanges();
    }

    /// <summary>
    /// Pointer entered/left the widget window. For an auto-hide dock this slides
    /// the bar out on entry and schedules it to tuck away after leaving.
    /// </summary>
    public void NotifyPointerOver(bool inside)
    {
        if (_placement is null || !IsDockMode || !quoteService.Settings.DockAutoHide)
        {
            return;
        }
        _pointerOver = inside;
        if (inside)
        {
            _dockHideTimer?.Stop();
            _placement.SetDockHidden(false);
        }
        else
        {
            ScheduleDockHide(DockHideDelayMilliseconds);
        }
    }

    /// <summary>Test-friendly view of the auto-hide state (true while tucked away).</summary>
    public bool IsDockHidden => _placement?.DockHidden == true;

    private void RestartDockAutoHide()
    {
        _dockHideTimer?.Stop();
        _pointerOver = false;
        if (_placement is null || !IsDockMode || !quoteService.Settings.DockAutoHide)
        {
            return;
        }
        // Entering the dock shows it once so the user knows where it lives, then
        // it tucks itself away unless the pointer is resting on it.
        _placement.SetDockHidden(false);
        ScheduleDockHide(DockRevealHoldMilliseconds);
    }

    private void ScheduleDockHide(int delayMilliseconds)
    {
        _dockHideTimer?.Stop();
        _dockHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMilliseconds) };
        _dockHideTimer.Tick += (_, _) =>
        {
            _dockHideTimer?.Stop();
            if (_placement is null || !IsDockMode || !quoteService.Settings.DockAutoHide
                || !_placement.DockAutoHide)
            {
                return;
            }
            if (_pointerOver || _window is InputElement { IsPointerOver: true })
            {
                return;
            }
            _placement.SetDockHidden(true);
        };
        _dockHideTimer.Start();
    }

    /// <summary>Restore the original wallpaper and release the shell reservation on exit.</summary>
    public void Shutdown()
    {
        _dockHideTimer?.Stop();
        _themeTimer?.Stop();
        var settings = quoteService.Settings;
        if (settings.WallpaperEnabled && settings.WallpaperRestoreOnExit)
        {
            wallpaperService.Restore();
        }
        _placement?.Dispose();
    }

    private static bool DetectDarkTheme() => !SystemBackdrop.IsSystemLightTheme();

    private void NotifyVisualChanges()
    {
        foreach (var name in new[]
        {
            nameof(IsDockMode), nameof(IsWallpaperOverlay), nameof(IsHanging), nameof(ShowActionsBar),
            nameof(WallpaperBackendText), nameof(VersionText), nameof(ModeLabel),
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
        SetStatus(UiText.Instance.StatusUpdating);
        var result = await quoteService.RefreshAsync(CancellationToken.None);
        RefreshDisplay(result.Sentence);
        if (result.Outcome is RefreshOutcome.Updated or RefreshOutcome.Duplicate)
        {
            _ = ApplyWallpaperIfNeeded();
        }
        SetStatus(result.Message, result.Outcome is RefreshOutcome.Updated or RefreshOutcome.Duplicate);
    }

    private async Task ApplyWallpaperIfNeeded()
    {
        if (!quoteService.Settings.WallpaperEnabled || !wallpaperService.IsBackendSupported)
        {
            return;
        }
        try
        {
            await wallpaperService.ApplyCurrentAsync();
        }
        catch
        {
            // Wallpaper failure must never break the widget refresh.
        }
    }

    [RelayCommand]
    private async Task ApplyWallpaperNowAsync()
    {
        if (!wallpaperService.IsBackendSupported)
        {
            SetStatus(UiText.Instance.StatusWallpaperUnsupported, true);
            return;
        }
        try
        {
            var path = await wallpaperService.ApplyCurrentAsync(force: true);
            SetStatus(path is null ? UiText.Instance.StatusWallpaperFailed : UiText.Instance.StatusWallpaperApplied, true);
        }
        catch
        {
            SetStatus(UiText.Instance.StatusWallpaperFailed, true);
        }
    }

    [RelayCommand]
    private void RestoreWallpaper()
    {
        SetStatus(wallpaperService.Restore() ? UiText.Instance.StatusWallpaperRestored : UiText.Instance.StatusNoWallpaper, true);
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        var text = $"{quoteService.LastSentence.Text}\n{quoteService.LastSentence.DisplaySource}";
        await CopyTextAsync(text);
        SetStatus(UiText.Instance.StatusCopied, true);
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
        SetStatus(IsFavorite ? UiText.Instance.StatusFavorited : UiText.Instance.StatusUnfavorited, true);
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
            SetStatus(UiText.Instance.StatusOpenBrowserFailed);
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var settings = quoteService.Settings;
        var vm = new SettingsWindowViewModel(settings, VersionText, UpdateStatusText, WallpaperBackendText).Init();
        vm.ApplyWallpaperNowRequested += () => _ = ApplyWallpaperNowAsync();
        vm.RestoreWallpaperRequested += () => RestoreWallpaper();
        var window = new SettingsWindow { DataContext = vm };
        vm.Saved += updated =>
        {
            var previous = quoteService.Settings;
            // The display mode is authoritative: picking any mode other than
            // WallpaperOverlay exits wallpaper mode and turns the engine off.
            var leavingWallpaper = DisplayModePolicy.Apply(previous, updated);

            var languageChanged = !string.Equals(previous.Language, updated.Language, StringComparison.OrdinalIgnoreCase);
            quoteService.UpdateSettings(updated);
            if (updated.WallpaperEnabled)
            {
                // Capture after UpdateSettings so the snapshot is written to the
                // new settings object instead of being overwritten right after.
                wallpaperService.CaptureOriginalIfNeeded();
            }
            if (languageChanged)
            {
                CoreLang.Set(updated.Language);
                UiText.Instance.Reload();
                UpdateMenuText = UiText.Instance.UpdateCheck;
                UpdateStatusText = UiText.Instance.UpdateNotChecked;
            }
            AutoStartService.Apply(updated.StartWithSystem);
            ApplyDisplayMode(updated.Mode);
            _placement?.ClampToWorkArea();
            StartTimer();
            window.Close();
            if (updated.WallpaperEnabled)
            {
                _ = ApplyWallpaperIfNeeded();
            }
            else
            {
                if (leavingWallpaper && updated.WallpaperRestoreOnExit)
                {
                    wallpaperService.Restore();
                }
                _ = RefreshAsync();
            }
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
        _ = ApplyWallpaperIfNeeded();
        SetStatus(UiText.Instance.StatusRecalled, true);
    }

    private void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception)
        {
            SetStatus(UiText.Instance.StatusOpenLinkFailed);
        }
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        var ui = UiText.Instance;
        UpdateMenuText = ui.UpdateChecking;
        var result = await updateChecker.CheckAsync();
        if (result.IsUpdateAvailable)
        {
            UpdateStatusText = ui.UpdateAvailableStatus(result.LatestVersion!);
            UpdateMenuText = ui.UpdateAvailableMenu(result.LatestVersion!);
        }
        else if (result.LatestVersion is null)
        {
            UpdateStatusText = ui.UpdateUnavailable;
            UpdateMenuText = ui.UpdateCheck;
        }
        else
        {
            UpdateStatusText = ui.UpdateLatest(result.LatestVersion);
            UpdateMenuText = ui.UpdateCheck;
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
            SetStatus(UiText.Instance.UpdateOpenFailed);
        }
    }

    [RelayCommand]
    private void Exit()
    {
        Environment.Exit(0);
    }
}
