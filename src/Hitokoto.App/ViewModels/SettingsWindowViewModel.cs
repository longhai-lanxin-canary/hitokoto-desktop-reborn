using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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

public partial class SettingsWindowViewModel(
    AppSettings current,
    string versionText = "版本未知",
    string updateStatusText = "尚未检查更新") : ViewModelBase
{
    public event Action<AppSettings>? Saved;

    public string VersionText { get; } = versionText;
    public string UpdateStatusText { get; } = updateStatusText;

    public ObservableCollection<CategoryChoice> CategoryChoices { get; } = new(
        SentenceCategories.All.Select(c => new CategoryChoice(c.Code, c.Label, current.Categories.Contains(c.Code))));

    public IReadOnlyList<FontChoice> FontChoices { get; } = FontCatalog.Choices;

    public IReadOnlyList<string> Languages { get; } = ["zh-CN", "en"];

    public IReadOnlyList<DisplayModeOption> DisplayModes { get; } =
    [
        new("桌面挂件", "贴在壁纸层，Win+D 后仍可见；一张可拖动的半透明卡片", DesktopMode.DesktopWidget),
        new("顶部 Dock（云母）", "顶部贴靠的系统原生 Mica 顶栏；像任务栏一样预留工作区，其他窗口不会越过或遮住", DesktopMode.TopDock),
        new("普通置顶窗口", "可自由拖动的普通窗口，始终在最上层", DesktopMode.AlwaysOnTop)
    ];

    public string CategoryHint => "可多选；留空即从全部分类随机抽取（官方 c 参数支持重复）";

    public string ApiHint =>
        "全球线路限 2 QPS，海外线路 20 QPS 但有 2 秒缓存。客户端已按公益服务要求限流；" +
        "流量较大时建议按官方文档自行部署实例。";

    public string ModeHint =>
        "三种模式都会做屏幕边界检测；刷新后句子变长只会调整卡片高度，不会跑出屏幕。" +
        "顶部 Dock 会向系统申请固定顶栏区，最大化与贴靠窗口自动从它下方开始（Windows）。";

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
    private string language = current.Language;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    private string validationMessage = string.Empty;

    public bool IsCustomApi => ApiLine == 2;

    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    public SettingsWindowViewModel Init()
    {
        SelectedDisplayMode = DisplayModes.FirstOrDefault(m => m.Mode == current.Mode) ?? DisplayModes[0];
        SelectedFontChoice = FontCatalog.Find(current);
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

    [RelayCommand]
    private void Save()
    {
        if (ApiLine == 2 && !AppSettings.IsAcceptableEndpoint(ApiBaseUrl))
        {
            ValidationMessage = "自定义地址无效：官方域名已启用 HSTS，必须使用 HTTPS；仅本机自部署实例可用 HTTP。";
            return;
        }

        if (MaxLength < MinLength)
        {
            ValidationMessage = "最大长度不能小于最小长度。";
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
            StartWithSystem = StartWithSystem,
            Language = Language,
            WindowWidth = current.WindowWidth,
            WindowHeight = current.WindowHeight
        }.Normalize());
    }
}
