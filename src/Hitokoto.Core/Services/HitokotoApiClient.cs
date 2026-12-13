using System.Globalization;
using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;

namespace Hitokoto.Core.Services;

/// <summary>
/// Client for the v1 语句接口 documented at https://developer.hitokoto.cn/sentence/.
/// </summary>
public sealed class HitokotoApiClient(HttpClient httpClient)
{
    /// <summary>
    /// Builds a documented request: encode=json, charset=utf-8, repeated c parameters,
    /// optional min_length / max_length. Untyped "other" values would silently fall
    /// back to animation (a), so only valid category codes are emitted.
    /// </summary>
    public static Uri BuildRequestUri(
        string apiBaseUrl,
        IReadOnlyList<string> categories,
        int minLength = 0,
        int maxLength = 0)
    {
        if (!AppSettings.IsAcceptableEndpoint(apiBaseUrl))
        {
            throw new ArgumentException("API 地址必须是 HTTPS（或本机自部署实例的 HTTP）", nameof(apiBaseUrl));
        }

        var parts = new List<string> { "encode=json", "charset=utf-8" };
        foreach (var code in categories.Where(SentenceCategories.IsValid).Distinct().OrderBy(c => c))
        {
            parts.Add("c=" + Uri.EscapeDataString(code));
        }
        if (minLength > 0)
        {
            parts.Add("min_length=" + minLength.ToString(CultureInfo.InvariantCulture));
        }
        if (maxLength > 0)
        {
            parts.Add("max_length=" + maxLength.ToString(CultureInfo.InvariantCulture));
        }

        var builder = new UriBuilder(apiBaseUrl)
        {
            Path = new Uri(apiBaseUrl).AbsolutePath.TrimEnd('/') + "/",
            Query = string.Join("&", parts)
        };
        return builder.Uri;
    }

    public Task<Sentence> GetSentenceAsync(AppSettings settings, CancellationToken cancellationToken) =>
        GetSentenceAsync(BuildRequestUri(settings.ApiBaseUrl, settings.Categories,
            settings.MinLength, settings.MaxLength), cancellationToken);

    public async Task<Sentence> GetSentenceAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var sentence = await JsonSerializer.DeserializeAsync(
            stream,
            HitokotoJsonContext.Default.Sentence,
            cancellationToken);

        if (sentence is null || string.IsNullOrWhiteSpace(sentence.Text))
        {
            throw new JsonException("API 返回空内容");
        }
        return sentence;
    }
}
