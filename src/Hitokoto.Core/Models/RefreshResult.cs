namespace Hitokoto.Core.Models;

public enum RefreshOutcome
{
    /// <summary>A new sentence was fetched and displayed.</summary>
    Updated,
    /// <summary>A sentence arrived but duplicated the current one (line cache).</summary>
    Duplicate,
    /// <summary>Request skipped because of the polite-request interval or backoff.</summary>
    Throttled,
    /// <summary>Request failed; cached sentence is being displayed.</summary>
    Failed
}

/// <summary>
/// Structured result so the UI never claims "已更新" when it actually served a cache.
/// </summary>
public sealed record RefreshResult(
    RefreshOutcome Outcome,
    Sentence Sentence,
    string Message,
    TimeSpan RetryAfter = default);
