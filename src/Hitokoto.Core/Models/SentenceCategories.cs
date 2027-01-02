namespace Hitokoto.Core.Models;

/// <summary>
/// Official sentence types from https://developer.hitokoto.cn/sentence/ (section "句子类型（参数）").
/// Type "j" (网易云) was disabled on 2022-11-18 and is deliberately not offered.
/// </summary>
public static class SentenceCategories
{
    public const string GlobalEndpoint = "https://v1.hitokoto.cn";
    public const string InternationalEndpoint = "https://international.v1.hitokoto.cn";
    public const string PermalinkPrefix = "https://hitokoto.cn/?uuid=";

    /// <summary>Global line is limited to 2 QPS; we stay well below it on purpose.</summary>
    public static readonly TimeSpan MinimumRequestInterval = TimeSpan.FromSeconds(2);

    /// <summary>International line caches identical requests for 2 seconds.</summary>
    public static readonly TimeSpan CacheTtl = TimeSpan.FromMilliseconds(2200);

    public static readonly IReadOnlyList<CategoryOption> All =
    [
        new("a", "动画"),
        new("b", "漫画"),
        new("c", "游戏"),
        new("d", "文学"),
        new("e", "原创"),
        new("f", "来自网络"),
        new("g", "其他"),
        new("h", "影视"),
        new("i", "诗词"),
        new("k", "哲学"),
        new("l", "抖机灵")
    ];

    private static readonly IReadOnlyDictionary<string, string> EnglishLabels =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["a"] = "Anime",
            ["b"] = "Comics",
            ["c"] = "Games",
            ["d"] = "Literature",
            ["e"] = "Original",
            ["f"] = "Internet",
            ["g"] = "Other",
            ["h"] = "Film & TV",
            ["i"] = "Poetry",
            ["k"] = "Philosophy",
            ["l"] = "Humor"
        };

    private static readonly HashSet<string> ValidCodes = All.Select(c => c.Code).ToHashSet();

    public static bool IsValid(string? code) =>
        !string.IsNullOrWhiteSpace(code) && ValidCodes.Contains(code);

    /// <summary>Category name in the active UI language; null/unknown means "all".</summary>
    public static string DisplayName(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || !ValidCodes.Contains(code))
        {
            return Localization.Language.Pick("全部分类", "All categories");
        }
        return Localization.Language.IsEnglish && EnglishLabels.TryGetValue(code, out var en)
            ? en
            : All.FirstOrDefault(c => c.Code == code)?.Label ?? code;
    }
}

public sealed record CategoryOption(string Code, string Label);
