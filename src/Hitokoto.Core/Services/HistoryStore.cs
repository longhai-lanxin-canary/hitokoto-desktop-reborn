using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;

namespace Hitokoto.Core.Services;

public sealed class HistoryStore
{
    private const int MaxEntries = 200;
    private readonly string _directory;
    private readonly string _file;

    public HistoryStore(string? directory = null)
    {
        _directory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HitokotoDesktop");
        _file = Path.Combine(_directory, "history.json");
    }

    public List<HistoryEntry> Load()
    {
        try
        {
            if (!File.Exists(_file))
            {
                return [];
            }
            var json = File.ReadAllText(_file);
            return JsonSerializer.Deserialize(json, HitokotoJsonContext.Default.ListHistoryEntry) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Add(Sentence sentence)
    {
        if (string.IsNullOrWhiteSpace(sentence.Text))
        {
            return;
        }

        var entries = Load();
        entries.RemoveAll(e => e.Uuid == sentence.Uuid);
        entries.Insert(0, new HistoryEntry
        {
            Uuid = sentence.Uuid,
            Text = sentence.Text,
            Source = sentence.DisplaySource,
            FetchedAt = DateTimeOffset.Now.ToString("O")
        });

        Directory.CreateDirectory(_directory);
        File.WriteAllText(_file, JsonSerializer.Serialize(entries.Take(MaxEntries).ToList(), HitokotoJsonContext.Default.ListHistoryEntry));
    }

    public void SetFavorite(string uuid, bool favorite)
    {
        var entries = Load();
        var entry = entries.FirstOrDefault(e => e.Uuid == uuid);
        if (entry is null)
        {
            return;
        }
        entry.Favorite = favorite;
        File.WriteAllText(_file, JsonSerializer.Serialize(entries, HitokotoJsonContext.Default.ListHistoryEntry));
    }
}
