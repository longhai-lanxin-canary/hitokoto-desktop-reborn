using System.Text.Json.Serialization;

namespace Hitokoto.Core.Models;

/// <summary>
/// Response shape documented at https://developer.hitokoto.cn/sentence/ (section "返回信息").
/// </summary>
public sealed class Sentence
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("uuid")]
    public string Uuid { get; set; } = string.Empty;

    [JsonPropertyName("hitokoto")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("from")]
    public string From { get; set; } = string.Empty;

    [JsonPropertyName("from_who")]
    public string FromWho { get; set; } = string.Empty;

    [JsonPropertyName("creator")]
    public string Creator { get; set; } = string.Empty;

    [JsonPropertyName("creator_uid")]
    public int CreatorUid { get; set; }

    [JsonPropertyName("reviewer")]
    public int Reviewer { get; set; }

    [JsonPropertyName("commit_from")]
    public string CommitFrom { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = string.Empty;

    [JsonPropertyName("length")]
    public int Length { get; set; }

    /// <summary>
    /// The docs explicitly ask clients to link back to the service using the uuid.
    /// </summary>
    [JsonIgnore]
    public string Permalink => string.IsNullOrWhiteSpace(Uuid)
        ? "https://hitokoto.cn/"
        : SentenceCategories.PermalinkPrefix + Uri.EscapeDataString(Uuid);

    [JsonIgnore]
    public string CategoryName => SentenceCategories.DisplayName(Type);

    public string DisplaySource
    {
        get
        {
            var source = string.IsNullOrWhiteSpace(FromWho) ? From : FromWho;
            var work = string.IsNullOrWhiteSpace(FromWho) ? string.Empty : From;
            if (!string.IsNullOrWhiteSpace(work) && work != FromWho)
            {
                return $"{source}「{work}」";
            }
            return source;
        }
    }
}
