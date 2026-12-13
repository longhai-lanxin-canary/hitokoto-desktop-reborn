namespace Hitokoto.Core.Models;

public sealed class HistoryEntry
{
    public string Uuid { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string FetchedAt { get; set; } = string.Empty;
    public bool Favorite { get; set; }
}
