using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.App.Localization;
using Hitokoto.App.Platform;
using Hitokoto.Core.Abstractions;
using Hitokoto.Core.Models;

namespace Hitokoto.App.ViewModels;

public sealed partial class CategoryChoice(string code, string label, bool selected) : ObservableObject
{
    public string Code { get; } = code;
    public string Label { get; } = label;

    [ObservableProperty]
    private bool isSelected = selected;
}

public sealed record DisplayModeOption(string Label, string Description, DesktopMode Mode);

public sealed record LanguageOption(string Label, string Value);

public partial class SettingsWindowViewModel(
    AppSettings current,
    string? versionText = null,
    string? updateStatusText = null,
    string? wallpaperBackendText = null) : ViewModelBase
{
    public event Action<AppSettings>? Saved;
    public event Action? ApplyWallpaperNowRequested;
    public event Action? RestoreWallpaperRequested;

    public string VersionText { get; } = versionText ?? UiText.Instance.Version(UiText.Instance.VersionUnknown);
    public string UpdateStatusText { get; } = updateStatusText ?? UiText.Instance.UpdateNotChecked;

    public ObservableCollection<CategoryChoice> CategoryChoices { get; } = new(
        SentenceCategories.All.Select(c =>
            new CategoryChoice(c.Code, SentenceCategories.DisplayName(c.Code), current.Categories.Contains(c.Code))));

    public IReadOnlyList<FontChoice> FontChoices { get; } = FontCatalog.Choices;

    public IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new("简体中文", "zh-CN"),
        new("English", "en")
    ];

    public IReadOnlyList<DisplayModeOption> DisplayModes { get; } =
    [
        new(UiText.Instance.ModeWidgetTitle, UiText.Instance.ModeWidgetDescription, DesktopMode.DesktopWidget),
        new(UiText.Instance.ModeDockTitle, UiText.Instance.ModeDockDescription, DesktopMode.TopDock),
        new(UiText.Instance.ModeAlwaysOnTopTitle, UiText.Instance.ModeAlwaysOnTopDescription, DesktopMode.AlwaysOnTop),
        new(UiText.Instance.ModeWallpaperTitle, UiText.Instance.ModeWallpaperDescription, DesktopMode.WallpaperOverlay)
    ];

    public string CategoryHint => UiText.Instance.CategoryHint;

    public string ApiHint => UiText.Instance.ApiHint;

    public string ModeHint => UiText.Instance.ModeHint;

    public string WallpaperBackendText { get; } =
        wallpaperBackendText ?? UiText.Instance.WallpaperBackendUnsupported;

    public string WallpaperHint => UiText.Instance.WallpaperHint;

    public const string PreviewText = "山中何事？松花酿酒，春水煎茶。";

    [ObservableProperty]
    private DisplayModeOption? selectedDisplayMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewFontFamily))]
    private FontChoice? selectedFontChoice;

    public FontFamily PreviewFontFamily => SelectedFontChoice?.Family ?? FontFamily.Default;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewFontSize))]
    private int fontSize = current.FontSize;

    public double PreviewFontSize => Math.Clamp(FontSize, 14, 34);

    [ObservableProperty]
    private int intervalSeconds = current.IntervalSeconds;

    [ObservableProperty]
    private int minLength = current.MinLength;

    [ObservableProperty]
    private int maxLength = current.MaxLength;

    [ObservableProperty]
    private int apiLine = current.ApiLine;

    [ObservableProperty]
    private string apiBaseUrl = current.ApiBaseUrl;

    [ObservableProperty]
    private double opacity = current.Opacity;

    [ObservableProperty]
    private bool startWithSystem = current.StartWithSystem;

    [ObservableProperty]
    private bool dockAutoHide = current.DockAutoHide;

    [ObservableProperty]
    private bool wallpaperEnabled = current.WallpaperEnabled;

    [ObservableProperty]
    private bool wallpaperRestoreOnExit = current.WallpaperRestoreOnExit;

    [ObservableProperty]
    private LanguageOption? selectedLanguage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    private string validationMessage = string.Empty;

    public bool IsCustomApi => ApiLine == 2;

    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    public SettingsWindowViewModel Init()
    {
        SelectedDisplayMode = DisplayModes.FirstOrDefault(m => m.Mode == current.Mode) ?? DisplayModes[0];
        SelectedFontChoice = FontCatalog.Find(current);
        SelectedLanguage = Languages.FirstOrDefault(l =>
                              string.Equals(l.Value, current.Language, StringComparison.OrdinalIgnoreCase))
                          ?? Languages[0];
        return this;
    }

    partial void OnApiLineChanged(int value)
    {
        OnPropertyChanged(nameof(IsCustomApi));
        ValidationMessage = string.Empty;
        if (value == 0)
        {
            ApiBaseUrl = SentenceCategories.GlobalEndpoint;
        }
        else if (value == 1)
        {
            ApiBaseUrl = SentenceCategories.InternationalEndpoint;
        }
    }

    partial void OnWallpaperEnabledChanged(bool value)
    {
        if (value)
        {
            SelectedDisplayMode = DisplayModes.FirstOrDefault(m => m.Mode == DesktopMode.WallpaperOverlay);
        }
        else if (SelectedDisplayMode?.Mode == DesktopMode.WallpaperOverlay)
        {
            SelectedDisplayMode = ResolveFallbackMode();
        }
    }

    partial void OnSelectedDisplayModeChanged(DisplayModeOption? value)
    {
        if (value is null)
        {
            return;
        }
        if (value.Mode == DesktopMode.WallpaperOverlay)
        {
            if (!WallpaperEnabled)
            {
                WallpaperEnabled = true;
            }
        }
        else if (WallpaperEnabled)
        {
            // Choosing any other display mode exits wallpaper mode. Leaving the
            // engine flag on would make Save force WallpaperOverlay back, which
            // locked the user into wallpaper mode.
            WallpaperEnabled = false;
        }
    }

    /// <summary>The last non-wallpaper mode, never WallpaperOverlay itself.</summary>
    private DisplayModeOption ResolveFallbackMode()
    {
        var fallback = current.ModeBeforeWallpaper;
        if (fallback == DesktopMode.WallpaperOverlay)
        {
            fallback = DesktopMode.DesktopWidget;
        }
        return DisplayModes.FirstOrDefault(m => m.Mode == fallback) ?? DisplayModes[0];
    }

    [RelayCommand]
    private void ApplyWallpaperNow() => ApplyWallpaperNowRequested?.Invoke();

    [RelayCommand]
    private void RestoreWallpaper() => RestoreWallpaperRequested?.Invoke();

    [RelayCommand]
    private void Save()
    {
        if (ApiLine == 2 && !AppSettings.IsAcceptableEndpoint(ApiBaseUrl))
        {
            ValidationMessage = UiText.Instance.ValidationEndpoint;
            return;
        }

        if (MaxLength < MinLength)
        {
            ValidationMessage = UiText.Instance.ValidationLength;
            return;
        }

        var mode = SelectedDisplayMode?.Mode ?? DesktopMode.DesktopWidget;
        Saved?.Invoke(new AppSettings
        {
            IntervalSeconds = Math.Max(5, IntervalSeconds),
            Categories = CategoryChoices.Where(c => c.IsSelected).Select(c => c.Code).ToList(),
            MinLength = MinLength,
            MaxLength = MaxLength,
            ApiLine = ApiLine,
            ApiBaseUrl = ApiBaseUrl,
            FontSize = Math.Clamp(FontSize, 12, 72),
            FontFamilyName = SelectedFontChoice?.Value ?? string.Empty,
            Opacity = Math.Clamp(Opacity, 0.1, 1.0),
            Mode = mode,
            DesktopMode = mode == DesktopMode.DesktopWidget,
            DockAutoHide = DockAutoHide,
            StartWithSystem = StartWithSystem,
            Language = SelectedLanguage?.Value ?? current.Language,
            WindowWidth = current.WindowWidth,
            WindowHeight = current.WindowHeight,
            WallpaperEnabled = WallpaperEnabled,
            WallpaperRestoreOnExit = WallpaperRestoreOnExit,
            WallpaperOriginalPath = current.WallpaperOriginalPath,
            WallpaperOriginalStyle = current.WallpaperOriginalStyle,
            WallpaperImagePath = current.WallpaperImagePath,
            ModeBeforeWallpaper = current.Mode == DesktopMode.WallpaperOverlay
                ? current.ModeBeforeWallpaper == DesktopMode.WallpaperOverlay
                    ? DesktopMode.DesktopWidget
                    : current.ModeBeforeWallpaper
                : current.Mode
        }.Normalize());
    }
}
