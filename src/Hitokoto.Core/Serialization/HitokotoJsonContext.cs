using System.Text.Json.Serialization;
using Hitokoto.Core.Models;

namespace Hitokoto.Core.Serialization;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Sentence))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(List<HistoryEntry>))]
[JsonSerializable(typeof(List<string>))]
public partial class HitokotoJsonContext : JsonSerializerContext
{
}
