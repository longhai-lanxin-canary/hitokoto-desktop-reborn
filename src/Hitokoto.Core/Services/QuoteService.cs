using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;

namespace Hitokoto.Core.Services;

public sealed class QuoteService
{
    private readonly HitokotoApiClient _apiClient;
    private readonly SettingsStore _settingsStore;
    private readonly HistoryStore _historyStore;
    private readonly string _cacheFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HitokotoDesktop",
        "last.json");

    public QuoteService(HitokotoApiClient apiClient, SettingsStore settingsStore, HistoryStore historyStore)
    {
        _apiClient = apiClient;
        _settingsStore = settingsStore;
        _historyStore = historyStore;
        Settings = settingsStore.Load();
        LastSentence = LoadCache();
    }

    public AppSettings Settings { get; private set; }

    public Sentence LastSentence { get; private set; }

    public void UpdateSettings(AppSettings settings)
    {
        Settings = settings;
        _settingsStore.Save(settings);
    }

    public async Task<Sentence> RefreshAsync(CancellationToken cancellationToken)
    {
        try
        {
            var sentence = await _apiClient.GetSentenceAsync(
                Settings.ApiBaseUrl,
                string.IsNullOrWhiteSpace(Settings.Category) ? null : Settings.Category,
                cancellationToken);
            LastSentence = sentence;
            SaveCache(sentence);
            _historyStore.Add(sentence);
            return sentence;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return LastSentence;
        }
    }

    public void ToggleFavorite()
    {
        if (string.IsNullOrWhiteSpace(LastSentence.Uuid))
        {
            return;
        }
        var entries = _historyStore.Load();
        var current = entries.FirstOrDefault(e => e.Uuid == LastSentence.Uuid);
        _historyStore.SetFavorite(LastSentence.Uuid, current?.Favorite != true);
    }

    public bool IsFavorite()
    {
        if (string.IsNullOrWhiteSpace(LastSentence.Uuid))
        {
            return false;
        }
        return _historyStore.Load().FirstOrDefault(e => e.Uuid == LastSentence.Uuid)?.Favorite == true;
    }

    private Sentence LoadCache()
    {
        try
        {
            if (!File.Exists(_cacheFile))
            {
                return new Sentence { Text = "正在获取一言…" };
            }
            var json = File.ReadAllText(_cacheFile);
            return JsonSerializer.Deserialize(json, HitokotoJsonContext.Default.Sentence)
                   ?? new Sentence { Text = "正在获取一言…" };
        }
        catch
        {
            return new Sentence { Text = "正在获取一言…" };
        }
    }

    private void SaveCache(Sentence sentence)
    {
        try
        {
            var dir = Path.GetDirectoryName(_cacheFile);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(_cacheFile, JsonSerializer.Serialize(sentence, HitokotoJsonContext.Default.Sentence));
        }
        catch
        {
            // 缓存失败不影响主流程
        }
    }
}
