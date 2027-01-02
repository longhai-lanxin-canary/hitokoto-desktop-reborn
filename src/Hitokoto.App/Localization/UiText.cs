using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using Hitokoto.Core.Localization;

namespace Hitokoto.App.Localization;

/// <summary>
/// Every UI string in the App layer, switched as one unit by the persisted
/// language setting. XAML binds to <c>L.*</c>; after <see cref="Reload"/> all
/// bindings re-evaluate and the tray menu is rebuilt.
/// </summary>
public sealed class UiText : ObservableObject
{
    public static UiText Instance { get; } = new();

    public static event Action? LanguageChanged;

    private static string T(string chinese, string english) => Language.Pick(chinese, english);

    /// <summary>Re-publishes every string after <see cref="Language"/> has changed.</summary>
    public void Reload()
    {
        foreach (var property in typeof(UiText).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.Name != nameof(Instance))
            {
                OnPropertyChanged(property.Name);
            }
        }
        LanguageChanged?.Invoke();
    }

    // ---- common actions ----
    public string RefreshQuote => T("换一句", "New quote");
    public string Copy => T("复制", "Copy");
    public string ToggleFavorite => T("收藏 / 取消", "Favorite");
    public string ViewOnSite => T("在官网查看本句", "View on hitokoto.cn");
    public string HistoryAndFavorites => T("历史与收藏", "History & Favorites");
    public string Settings => T("设置", "Settings");
    public string Save => T("保存", "Save");
    public string HintLine => T(
        "双击句子跳转一言官网 · 拖动可移动 · 空格换一句 / C 复制 / F 收藏 / O 官网 / H 历史 / S 设置 / W 应用壁纸",
        "Double-click quote to open hitokoto.cn · drag to move · Space new / C copy / F favorite / O site / H history / S settings / W wallpaper");

    // ---- tray ----
    public string TrayTooltip => T("Hitokoto - 一言", "Hitokoto - Desktop");
    public string TrayApplyWallpaper => T("立即应用一言壁纸", "Apply quote wallpaper now");
    public string TrayRestoreWallpaper => T("还原原壁纸", "Restore original wallpaper");
    public string TrayHistory => T("历史与收藏…", "History & Favorites…");
    public string TraySettings => T("设置…", "Settings…");
    public string TrayOpenReleases => T("打开下载页", "Open downloads page");
    public string TrayExit => T("退出", "Quit");

    // ---- main window / status ----
    public string UpdateNotChecked => T("尚未检查更新", "Updates not checked yet");
    public string UpdateCheck => T("检查更新", "Check for updates");
    public string UpdateChecking => T("检查更新中…", "Checking for updates…");
    public string UpdateUnavailable => T("无法检查更新（离线或超时）", "Unable to check for updates (offline or timed out)");
    public string UpdateOpenFailed => T("无法打开下载页", "Unable to open the downloads page");
    public string StatusUpdating => T("更新中…", "Updating…");
    public string StatusCopied => T("已复制", "Copied");
    public string StatusFavorited => T("已收藏", "Added to favorites");
    public string StatusUnfavorited => T("已取消收藏", "Removed from favorites");
    public string StatusOpenBrowserFailed => T("无法打开浏览器", "Unable to open the browser");
    public string StatusOpenLinkFailed => T("无法打开链接", "Unable to open the link");
    public string StatusWallpaperUnsupported => T("当前系统不支持自动设壁纸", "Automatic wallpaper changes are not supported on this system");
    public string StatusWallpaperFailed => T("壁纸生成失败", "Failed to render the wallpaper");
    public string StatusWallpaperApplied => T("已应用一言壁纸", "Quote wallpaper applied");
    public string StatusWallpaperRestored => T("已还原原壁纸", "Original wallpaper restored");
    public string StatusNoWallpaper => T("没有可还原的壁纸记录", "No saved wallpaper to restore");
    public string StatusRecalled => T("已回显历史句子（未重新取句）", "Restored from history (no request sent)");
    public string WallpaperBackendUnsupported => T("当前系统不支持自动设壁纸（仅浮层可用）", "Automatic wallpaper changes are not supported (overlay only)");

    public string VersionUnknown => T("版本未知", "Unknown version");
    public string Version(string version) => T($"版本 {version}", $"Version {version}");
    public string UpdateAvailableStatus(string version) => T($"发现新版本 {version}", $"New version {version} is available");
    public string UpdateAvailableMenu(string version) => T($"新版本 {version}", $"New version {version}");
    public string UpdateLatest(string version) => T($"已是最新版本 {version}", $"Up to date ({version})");

    // ---- history window ----
    public string HistoryTitle => T("历史与收藏 - Hitokoto", "History & Favorites - Hitokoto");
    public string FavoritesOnly => T("仅看收藏", "Favorites only");
    public string ReloadList => T("刷新列表", "Reload");
    public string HistoryHintText => T(
        "右键挂件或使用托盘菜单可打开此窗口；点击句子可在一言官网查看该句完整信息。",
        "Open this window from the tray menu; double-click a quote to show it in the widget.");
    public string ShowInWidget => T("回显到挂件", "Show in widget");
    public string FavoriteBadge => T("★ 已收藏", "★ Favorite");
    public string HistoryInitial => T("双击条目可回显到挂件", "Double-click an entry to show it");
    public string HistoryEmpty => T("暂无记录", "No entries yet");
    public string HistoryCount(int count) => T($"共 {count} 条", $"{count} entries");
    public string HistoryShown => T("已回显到挂件", "Shown in widget");

    // ---- settings window ----
    public string SettingsTitle => T("设置 - Hitokoto", "Settings - Hitokoto");
    public string SettingsHeader => T("设置", "Settings");

    public string GroupQuotes => T("取句", "Quotes");
    public string CategoryLabel => T("句子分类", "Categories");
    public string CategoryHint => T(
        "可多选；留空即从全部分类随机抽取（官方 c 参数支持重复）",
        "Multi-select; leave empty to draw from all categories (the official c parameter may repeat)");
    public string RetiredCategoryNote => T(
        "注：j（网易云）已于 2022-11-18 停用，故不提供。",
        "Note: type j (NetEase Cloud Music) was retired on 2022-11-18 and is not offered.");
    public string LengthLabel => T("最小长度 / 最大长度", "Min / max length");
    public string LengthHint => T(
        "对应官方 min_length / max_length；接口默认上限 30 字，挂件默认放宽到 100 字。",
        "Maps to the official min_length / max_length; the API default caps at 30 characters, the widget widens it to 100 by default.");
    public string IntervalLabel => T("刷新间隔（秒）", "Refresh interval (seconds)");
    public string ApiLineLabel => T("API 线路", "API line");
    public string ApiLineGlobal => T("全球线路 v1.hitokoto.cn（2 QPS）", "Global line v1.hitokoto.cn (2 QPS)");
    public string ApiLineInternational => T(
        "海外线路 international.v1.hitokoto.cn（20 QPS，2 秒缓存）",
        "International line international.v1.hitokoto.cn (20 QPS, 2s cache)");
    public string ApiLineCustom => T("自部署 / 自定义实例", "Self-hosted / custom instance");
    public string ApiHint => T(
        "全球线路限 2 QPS，海外线路 20 QPS 但有 2 秒缓存。客户端已按公益服务要求限流；流量较大时建议按官方文档自行部署实例。",
        "The global line allows 2 QPS; the international line allows 20 QPS but caches for 2s. The client already paces requests politely; for heavy traffic, self-host an instance as described in the official docs.");
    public string CustomApiLabel => T("自定义 API 地址", "Custom API base URL");

    public string GroupAppearance => T("外观与显示模式", "Appearance & display mode");
    public string DisplayModeLabel => T("显示模式", "Display mode");
    public string ModeWidgetTitle => T("桌面挂件", "Desktop widget");
    public string ModeWidgetDescription => T(
        "贴在壁纸层，Win+D 后仍可见；一张可拖动的半透明卡片",
        "Lives on the desktop layer and stays visible after Win+D; a draggable translucent card");
    public string ModeDockTitle => T("顶部 Dock（云母）", "Top dock (Mica)");
    public string ModeDockDescription => T(
        "顶部贴靠的系统原生 Mica 顶栏；可像任务栏一样自动隐藏，展开时贴靠顶部并预留工作区",
        "Native Mica bar pinned to the top edge; can auto-hide like the taskbar and reserves the work area while shown");
    public string ModeAlwaysOnTopTitle => T("普通置顶窗口", "Always-on-top window");
    public string ModeAlwaysOnTopDescription => T(
        "可自由拖动的普通窗口，始终在最上层",
        "A free-floating normal window that always stays on top");
    public string ModeWallpaperTitle => T("壁纸展板 + 浮层", "Wallpaper poster + strip");
    public string ModeWallpaperDescription => T(
        "官网主页海报作为系统壁纸，桌面层仅留一行操作条",
        "The hitokoto.cn poster as the system wallpaper, with only a slim action strip on the desktop");
    public string ModeHint => T(
        "所有模式都会做屏幕边界检测；刷新后句子变长只会调整卡片高度，不会跑出屏幕。" +
        "顶部 Dock 展开时会向系统申请固定顶栏区（Windows）；自动隐藏时收起并释放工作区，鼠标移到屏幕顶部即可滑出。",
        "Every mode clamps to the screen; longer sentences only grow the card height. The top dock reserves a top strip on Windows while shown; when auto-hidden it tucks away and frees the work area, sliding back as the pointer reaches the top edge.");
    public string MicaNote => T(
        "云母由 Windows 11 DWM 原生绘制；其他平台自动降级为半透明顶栏。",
        "Mica is painted natively by Windows 11 DWM; other platforms fall back to a translucent top bar.");
    public string DockAutoHideLabel => T("自动隐藏 Dock", "Auto-hide dock");
    public string DockAutoHideHint => T(
        "仅顶部 Dock 生效：鼠标移开后上滑收起，鼠标碰到屏幕顶部边缘时滑出；隐藏期间不占用工作区。",
        "Top dock only: tucks away above the edge when the pointer leaves and slides out when the pointer touches the top edge; the work area is freed while hidden.");
    public string FontLabel => T("字体族 / 字体大小", "Font family / size");
    public string PreviewLabel => T("字体预览（保存后应用到挂件）", "Font preview (applied to the widget after saving)");
    public string PreviewText => T("山中何事？松花酿酒，春水煎茶。", "What is there in the mountains? Pine blossoms brew wine, spring water boils tea.");
    public string OpacityLabel => T("不透明度", "Opacity");
    public string OpacityHint => T(
        "仅作用于悬挂卡片的半透明底色；云母顶栏由系统绘制。",
        "Only affects the translucent card background; the Mica dock is drawn by the system.");
    public string StartWithSystem => T("开机自启", "Start with the system");
    public string LanguageLabel => T("语言", "Language");

    public string GroupWallpaper => T("壁纸引擎（官网展板）", "Wallpaper engine (hitokoto.cn poster)");
    public string WallpaperEnabledLabel => T("随句刷新系统壁纸", "Refresh system wallpaper with each quote");
    public string WallpaperRestoreLabel => T("关闭或退出时还原原壁纸", "Restore the original wallpaper when disabled or on exit");
    public string WallpaperHint => T(
        "按 hitokoto.cn 主页 1:1 渲染展板（官网背景图压暗、直角引号、居中句子、作者行、页脚），" +
        "不含主页交互按钮；输出分辨率跟随主屏，随每次取句自动换壁纸。" +
        "开启后显示模式自动切到「壁纸展板 + 浮层」，桌面层只保留一行操作条；" +
        "重新选择其他显示模式或取消勾选即退出壁纸模式（按需还原原壁纸）。",
        "Renders the hitokoto.cn poster 1:1 (darkened official background, corner brackets, centred quote, author line, footer) without the site's buttons; output follows the primary screen and changes with every quote. Enabling it switches the mode to \"Wallpaper poster + strip\", leaving only a slim action strip on the desktop. Picking any other display mode or unchecking this option exits wallpaper mode (restoring the original wallpaper if enabled).");
    public string ApplyNow => T("立即应用当前句", "Apply current quote now");
    public string RestoreNow => T("还原原壁纸", "Restore original wallpaper");

    public string GroupAbout => T("版本与更新", "Version & updates");
    public string UpdateNote => T(
        "更新检查使用 GitHub Releases，可在托盘菜单手动触发或打开下载页。",
        "Updates are checked via GitHub Releases; trigger a check or open the downloads page from the tray menu.");

    public string ValidationEndpoint => T(
        "自定义地址无效：官方域名已启用 HSTS，必须使用 HTTPS；仅本机自部署实例可用 HTTP。",
        "Invalid custom URL: official domains use HSTS so HTTPS is required; plain HTTP is only allowed for a local instance.");
    public string ValidationLength => T("最大长度不能小于最小长度。", "Max length cannot be smaller than min length.");
}
