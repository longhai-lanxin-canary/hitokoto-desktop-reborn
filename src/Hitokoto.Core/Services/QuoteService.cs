using System.Text.Json;
using Hitokoto.Core.Models;
using Hitokoto.Core.Serialization;

namespace Hitokoto.Core.Services;

/// <summary>
/// Owns the sentence lifecycle: polite request pacing, failure backoff,
/// duplicate suppression, cache fallback and history.
///
/// The API is a公益性 service with a 2 QPS global limit, and the international
/// line caches identical requests for 2s. See https://developer.hitokoto.cn/sentence/.
/// </summary>
public sealed class QuoteService
{
    private readonly HitokotoApiClient _apiClient;
    private readonly SettingsStore _settingsStore;
    private readonly HistoryStore _historyStore;
    private readonly string _cacheFile;
    private readonly Func<DateTimeOffset> _clock;
    private readonly TimeSpan _minimumInterval;
    private readonly TimeSpan _cacheTtl;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private DateTimeOffset _nextAllowedAt = DateTimeOffset.MinValue;
    private int _failureCount;
    private string _throttleReason = "polite";

    public QuoteService(
        HitokotoApiClient apiClient,
        SettingsStore settingsStore,
        HistoryStore historyStore,
        string? cacheDirectory = null,
        Func<DateTimeOffset>? clock = null,
        TimeSpan? minimumInterval = null,
        TimeSpan? cacheTtl = null)
    {
        _apiClient = apiClient;
        _settingsStore = settingsStore;
        _historyStore = historyStore;
        var directory = cacheDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HitokotoDesktop");
        _cacheFile = Path.Combine(directory, "last.json");
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _minimumInterval = minimumInterval ?? SentenceCategories.MinimumRequestInterval;
        _cacheTtl = cacheTtl ?? SentenceCategories.CacheTtl;
        Settings = settingsStore.Load();
        LastSentence = LoadCache();
    }

    public AppSettings Settings { get; private set; }

    public Sentence LastSentence { get; private set; }

    public DateTimeOffset NextAllowedAt => _nextAllowedAt;

    public void UpdateSettings(AppSettings settings)
    {
        Settings = settings.Normalize();
        _settingsStore.Save(Settings);
        // A changed endpoint/length filter should be usable immediately.
        // Saving settings is a deliberate low-frequency action, so this cannot
        // be used to hammer the API the way repeated "换一句" clicks could.
        _failureCount = 0;
        _throttleReason = "polite";
        _nextAllowedAt = DateTimeOffset.MinValue;
    }

    /// <summary>Shows a previously collected sentence again without a network request.</summary>
    public void Recall(HistoryEntry entry)
    {
        LastSentence = new Sentence
        {
            Uuid = entry.Uuid,
            Text = entry.Text,
            From = entry.Source
        };
    }

    public async Task<RefreshResult> RefreshAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var now = _clock();
            if (now < _nextAllowedAt)
            {
                var wait = _nextAllowedAt - now;
                var seconds = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));
                var message = _throttleReason == "backoff"
                    ? Localization.Language.Pick(
                        $"网络异常，{seconds} 秒后重试（显示缓存）",
                        $"Network error, retrying in {seconds}s (showing cache)")
                    : Localization.Language.Pick(
                        $"请求过于频繁，{seconds} 秒后可刷新",
                        $"Too many requests, refresh in {seconds}s");
                return new RefreshResult(RefreshOutcome.Throttled, LastSentence, message, wait);
            }

            try
            {
                var (sentence, duplicate) = await FetchWithDedupAsync(cancellationToken);
                _failureCount = 0;
                _throttleReason = "polite";
                _nextAllowedAt = _clock() + _minimumInterval;

                if (!duplicate)
                {
                    LastSentence = sentence;
                    SaveCache(sentence);
                    _historyStore.Add(sentence);
                    return new RefreshResult(RefreshOutcome.Updated, sentence,
                        Localization.Language.Pick("已更新", "Updated"));
                }

                LastSentence = sentence;
                return new RefreshResult(RefreshOutcome.Duplicate, sentence,
                    Localization.Language.Pick("线路缓存：本句与上一句相同", "Line cache: same quote as before"));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                _failureCount++;
                var backoff = TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, Math.Min(_failureCount, 5)) * 2));
                _throttleReason = "backoff";
                _nextAllowedAt = _clock() + backoff;
                var seconds = (int)Math.Ceiling(backoff.TotalSeconds);
                return new RefreshResult(
                    RefreshOutcome.Failed,
                    LastSentence,
                    Localization.Language.Pick(
                        $"获取失败，显示缓存（{seconds} 秒后重试）",
                        $"Fetch failed, showing cache (retry in {seconds}s)"),
                    backoff);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<(Sentence Sentence, bool Duplicate)> FetchWithDedupAsync(CancellationToken cancellationToken)
    {
        var sentence = await _apiClient.GetSentenceAsync(Settings, cancellationToken);
        if (IsSameAsCurrent(sentence))
        {
            // The international line returns the same sentence within its 2s cache window.
            await Task.Delay(_cacheTtl, cancellationToken);
            sentence = await _apiClient.GetSentenceAsync(Settings, cancellationToken);
            if (IsSameAsCurrent(sentence))
            {
                return (sentence, true);
            }
        }
        return (sentence, false);
    }

    private bool IsSameAsCurrent(Sentence sentence) =>
        !string.IsNullOrWhiteSpace(sentence.Uuid) && sentence.Uuid == LastSentence.Uuid;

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

    public List<HistoryEntry> GetHistory() => _historyStore.Load();

    private Sentence LoadCache()
    {
        try
        {
            if (!File.Exists(_cacheFile))
            {
                return new Sentence { Text = Localization.Language.Pick("正在获取一言…", "Fetching a quote…") };
            }
            var json = File.ReadAllText(_cacheFile);
            return JsonSerializer.Deserialize(json, HitokotoJsonContext.Default.Sentence)
                   ?? new Sentence { Text = Localization.Language.Pick("正在获取一言…", "Fetching a quote…") };
        }
        catch
        {
            return new Sentence { Text = Localization.Language.Pick("正在获取一言…", "Fetching a quote…") };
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
