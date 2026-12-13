using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;
using Xunit;

namespace Hitokoto.Tests;

public class SentenceParsingTests
{
    [Fact]
    public void Parses_api_payload_with_snake_case_fields()
    {
        const string json = """
        {
          "id": 1,
          "uuid": "abc",
          "hitokoto": "测试句子",
          "type": "a",
          "from": "某某作品",
          "from_who": "某作者",
          "creator": "投稿人",
          "created_at": "2026-12-13"
        }
        """;

        var sentence = JsonSerializer.Deserialize(json, HitokotoJsonContext.Default.Sentence);

        Assert.NotNull(sentence);
        Assert.Equal("测试句子", sentence.Text);
        Assert.Equal("某作者「某某作品」", sentence.DisplaySource);
    }

    [Fact]
    public void Falls_back_to_from_when_from_who_missing()
    {
        var sentence = new Sentence { From = "佚名" };
        Assert.Equal("佚名", sentence.DisplaySource);
    }
}
