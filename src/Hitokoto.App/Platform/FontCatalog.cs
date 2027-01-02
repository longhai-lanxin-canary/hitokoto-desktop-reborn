using Avalonia.Media;
using Hitokoto.Core.Models;

namespace Hitokoto.App.Platform;

public sealed record FontChoice(string Label, FontFamily Family, string Value);

/// <summary>Installed system font families exposed to the settings combo box.</summary>
public static class FontCatalog
{
    private static IReadOnlyList<FontChoice>? _choices;
    private static string? _language;

    /// <summary>
    /// Rebuilt whenever the UI language changes so the "default" entry label
    /// follows it; system font names themselves are not translated.
    /// </summary>
    public static IReadOnlyList<FontChoice> Choices
    {
        get
        {
            var current = Hitokoto.Core.Localization.Language.Current;
            if (_choices is null || _language != current)
            {
                _choices = Build();
                _language = current;
            }
            return _choices;
        }
    }

    public static FontChoice Default => Choices[0];

    public static FontChoice Find(string? value) =>
        Choices.FirstOrDefault(c =>
            string.Equals(c.Value, value ?? string.Empty, StringComparison.OrdinalIgnoreCase))
        ?? Default;

    public static FontChoice Find(AppSettings settings) => Find(settings.FontFamilyName);

    private static IReadOnlyList<FontChoice> Build()
    {
        var choices = new List<FontChoice>
        {
            new(
                Hitokoto.Core.Localization.Language.Pick(
                    "默认（Inter / 系统回退）",
                    "Default (Inter / system fallback)"),
                FontFamily.Default,
                string.Empty)
        };
        try
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var family in FontManager.Current.SystemFonts)
            {
                var name = family?.Name?.Trim();
                if (string.IsNullOrEmpty(name) || name.Any(char.IsControl) || !seen.Add(name))
                {
                    continue;
                }
                choices.Add(new FontChoice(name, family!, name));
            }
        }
        catch
        {
            // Font enumeration is best-effort; the default entry always remains.
        }

        return [choices[0], .. choices.Skip(1).OrderBy(c => c.Label, StringComparer.OrdinalIgnoreCase)];
    }
}
