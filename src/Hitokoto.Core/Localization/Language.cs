namespace Hitokoto.Core.Localization;

/// <summary>
/// Process-wide UI language. Every user-facing string in Core (status messages,
/// category names, placeholders) picks between Chinese and English here, while
/// the App layer mirrors the same switch for its views and tray menu.
/// </summary>
public static class Language
{
    public const string Chinese = "zh-CN";
    public const string English = "en";

    public static string Current { get; private set; } = Chinese;

    public static bool IsEnglish => Current == English;

    public static bool IsEnglishCode(string? code) =>
        !string.IsNullOrWhiteSpace(code)
        && code.Trim().StartsWith("en", StringComparison.OrdinalIgnoreCase);

    public static void Set(string? language) =>
        Current = IsEnglishCode(language) ? English : Chinese;

    public static string Pick(string chinese, string english) =>
        IsEnglish ? english : chinese;
}
