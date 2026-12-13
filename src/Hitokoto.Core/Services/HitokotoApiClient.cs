using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;

namespace Hitokoto.Core.Services;

public sealed class HitokotoApiClient(HttpClient httpClient)
{
    public async Task<Sentence> GetSentenceAsync(string apiBaseUrl, string? category, CancellationToken cancellationToken)
    {
        var url = $"{apiBaseUrl.TrimEnd('/')}/?encode=json";
        if (!string.IsNullOrWhiteSpace(category))
        {
            url += $"&c={Uri.EscapeDataString(category)}";
        }

        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var sentence = await JsonSerializer.DeserializeAsync(
            stream,
            HitokotoJsonContext.Default.Sentence,
            cancellationToken);

        return sentence ?? throw new JsonException("API 返回空内容");
    }
}
