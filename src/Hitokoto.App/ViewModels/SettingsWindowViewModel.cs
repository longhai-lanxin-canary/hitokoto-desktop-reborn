using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hitokoto.Core.Models;

namespace Hitokoto.App.ViewModels;

public sealed partial class CategoryChoice(string code, string label, bool selected) : ObservableObject
{
    public string Code { get; } = code;
    public string Label { get; } = label;

    [ObservableProperty]
    private bool isSelected = selected;
}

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

    public string CategoryHint => "可多选；留空即从全部分类随机抽取（官方 c 参数支持重复）";

    public string ApiHint =>
        "全球线路限 2 QPS，海外线路 20 QPS 但有 2 秒缓存。客户端已按公益服务要求限流；" +
        "流量较大时建议按官方文档自行部署实例。";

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
    private int fontSize = current.FontSize;

    [ObservableProperty]
    private double opacity = current.Opacity;

    [ObservableProperty]
    private bool desktopMode = current.DesktopMode;

    [ObservableProperty]
    private bool startWithSystem = current.StartWithSystem;

    [ObservableProperty]
    private string language = current.Language;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    private string validationMessage = string.Empty;

    public bool IsCustomApi => ApiLine == 2;

    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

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

        Saved?.Invoke(new AppSettings
        {
            IntervalSeconds = Math.Max(5, IntervalSeconds),
            Categories = CategoryChoices.Where(c => c.IsSelected).Select(c => c.Code).ToList(),
            MinLength = MinLength,
            MaxLength = MaxLength,
            ApiLine = ApiLine,
            ApiBaseUrl = ApiBaseUrl,
            FontSize = Math.Clamp(FontSize, 12, 72),
            Opacity = Math.Clamp(Opacity, 0.1, 1.0),
            DesktopMode = DesktopMode,
            StartWithSystem = StartWithSystem,
            Language = Language,
            WindowWidth = current.WindowWidth,
            WindowHeight = current.WindowHeight
        }.Normalize());
    }
}
