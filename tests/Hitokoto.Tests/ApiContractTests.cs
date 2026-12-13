using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;
using Hitokoto.Core.Services;
using Xunit;

namespace Hitokoto.Tests;

/// <summary>
/// Contract checks against https://developer.hitokoto.cn/sentence/
/// </summary>
public class ApiContractTests
{
    [Fact]
    public void Builds_documented_query_with_repeated_c_and_length_bounds()
    {
        var uri = HitokotoApiClient.BuildRequestUri(
            "https://v1.hitokoto.cn", ["a", "c", "a"], 5, 100);

        Assert.Equal("https", uri.Scheme);
        Assert.Equal("/", uri.AbsolutePath);
        var query = uri.Query.TrimStart('?');
        Assert.Contains("encode=json", query);
        Assert.Contains("charset=utf-8", query);
        Assert.Contains("c=a", query);
        Assert.Contains("c=c", query);
        Assert.Contains("min_length=5", query);
        Assert.Contains("max_length=100", query);
        Assert.Equal(2, query.Split('&').Count(p => p.StartsWith("c=")));
    }

    [Fact]
    public void Omits_default_length_bounds_and_invalid_categories()
    {
        var query = HitokotoApiClient.BuildRequestUri(
            SentenceCategories.InternationalEndpoint, ["j", "?", "d"], 0, 0).Query;

        Assert.Contains("c=d", query);
        Assert.DoesNotContain("c=j", query);
        Assert.DoesNotContain("min_length", query);
        Assert.DoesNotContain("max_length", query);
    }

    [Fact]
    public void Rejects_plain_http_because_of_hsts()
    {
        Assert.False(AppSettings.IsAcceptableEndpoint("http://v1.hitokoto.cn"));
        Assert.Throws<ArgumentException>(() =>
            HitokotoApiClient.BuildRequestUri("http://example.com/api", []));
    }

    [Fact]
    public void Allows_loopback_http_for_self_hosted_instance()
    {
        var uri = HitokotoApiClient.BuildRequestUri("http://127.0.0.1:8000", ["b"]);
        Assert.Equal("http", uri.Scheme);
        Assert.Equal(8000, uri.Port);
        Assert.Contains("c=b", uri.Query);
    }

    [Fact]
    public void Normalize_migrates_legacy_category_and_drops_disabled_type()
    {
        var settings = new AppSettings
        {
            Category = "a,c&j",
            MinLength = 200,
            MaxLength = 10,
            ApiLine = 1
        }.Normalize();

        Assert.Equal(["a", "c"], settings.Categories);
        Assert.Equal(string.Empty, settings.Category);
        Assert.Equal(SentenceCategories.InternationalEndpoint, settings.ApiBaseUrl);
        Assert.Equal(10, settings.MinLength);
        Assert.Equal(200, settings.MaxLength);
    }

    [Fact]
    public void Sentence_exposes_permalink_and_full_api_fields()
    {
        const string json = """
        {
          "id": 7338,
          "uuid": "75a45fd4-4f2f-45eb-80cb-6f0a7bcdfaf2",
          "hitokoto": "用代码表达言语的魅力，用代码书写山河的壮丽。",
          "type": "f",
          "from": "一言开发者中心",
          "from_who": "一言",
          "creator": "DreamOne",
          "creator_uid": 9209,
          "reviewer": 4756,
          "commit_from": "web",
          "created_at": "1621833280",
          "length": 22
        }
        """;

        var sentence = JsonSerializer.Deserialize(json, HitokotoJsonContext.Default.Sentence);

        Assert.NotNull(sentence);
        Assert.Equal(9209, sentence.CreatorUid);
        Assert.Equal(4756, sentence.Reviewer);
        Assert.Equal("web", sentence.CommitFrom);
        Assert.Equal(22, sentence.Length);
        Assert.Equal("来自网络", sentence.CategoryName);
        Assert.Equal("一言「一言开发者中心」", sentence.DisplaySource);
        Assert.Equal(
            "https://hitokoto.cn/?uuid=75a45fd4-4f2f-45eb-80cb-6f0a7bcdfaf2",
            sentence.Permalink);
    }
}
