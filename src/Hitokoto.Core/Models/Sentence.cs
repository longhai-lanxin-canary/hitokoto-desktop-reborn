using System.Text.Json.Serialization;

namespace Hitokoto.Core.Models;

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

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = string.Empty;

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
