using System.Net;
using Hitokoto.Core.Models;
using Hitokoto.Core.Services;
using Xunit;

namespace Hitokoto.Tests;

public class QuoteServiceThrottleTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "hitokoto-tests-" + Guid.NewGuid().ToString("N"));

    public QuoteServiceThrottleTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, true);

    private (QuoteService Service, StubHandler Handler, Clock Clock) Create(
        Func<int, HttpResponseMessage> respond)
    {
        var handler = new StubHandler(respond);
        var clock = new Clock();
        var service = new QuoteService(
            new HitokotoApiClient(new HttpClient(handler)),
            new SettingsStore(_directory),
            new HistoryStore(_directory),
            _directory,
            () => clock.Now,
            TimeSpan.FromSeconds(2),
            TimeSpan.Zero);
        return (service, handler, clock);
    }

    private static HttpResponseMessage Json(int id, string uuid) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(
            $$"""{"id":{{id}},"uuid":"{{uuid}}","hitokoto":"句子 {{id}}","type":"a","from":"测试"}""")
    };

    [Fact]
    public async Task Throttles_rapid_manual_refresh()
    {
        var (service, handler, _) = Create(_ => Json(1, "u1"));

        var first = await service.RefreshAsync(CancellationToken.None);
        var second = await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(RefreshOutcome.Updated, first.Outcome);
        Assert.Equal(RefreshOutcome.Throttled, second.Outcome);
        Assert.Contains("请求过于频繁", second.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Applies_backoff_after_failure_and_reports_cache_honestly()
    {
        var (service, handler, clock) = Create(call => call == 1
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : Json(2, "u2"));

        var failed = await service.RefreshAsync(CancellationToken.None);
        Assert.Equal(RefreshOutcome.Failed, failed.Outcome);
        Assert.Contains("显示缓存", failed.Message);
        Assert.Equal(TimeSpan.FromSeconds(4), failed.RetryAfter);

        var throttled = await service.RefreshAsync(CancellationToken.None);
        Assert.Equal(RefreshOutcome.Throttled, throttled.Outcome);
        Assert.Contains("网络异常", throttled.Message);
        Assert.Equal(1, handler.Calls);

        clock.Advance(TimeSpan.FromSeconds(4));
        var recovered = await service.RefreshAsync(CancellationToken.None);
        Assert.Equal(RefreshOutcome.Updated, recovered.Outcome);
        Assert.Equal("句子 2", recovered.Sentence.Text);
    }

    [Fact]
    public async Task Deduplicates_sentence_returned_by_cached_line()
    {
        var (service, handler, clock) = Create(_ => Json(3, "u3"));

        var first = await service.RefreshAsync(CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(2));
        var second = await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(RefreshOutcome.Updated, first.Outcome);
        Assert.Equal(RefreshOutcome.Duplicate, second.Outcome);
        Assert.Contains("缓存", second.Message);
        Assert.Equal(3, handler.Calls); // 1 + 2 (second fetch + dedup retry)
        Assert.Single(service.GetHistory());
    }

    [Fact]
    public async Task Changing_settings_uses_new_endpoint_immediately()
    {
        var (service, handler, _) = Create(_ => Json(4, "u4"));
        await service.RefreshAsync(CancellationToken.None);

        service.UpdateSettings(new AppSettings
        {
            ApiLine = 1,
            Categories = ["d", "i"],
            MaxLength = 80
        });
        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal("international.v1.hitokoto.cn", handler.Urls[^1].Host);
        Assert.Contains("c=d", handler.Urls[^1].Query);
        Assert.Contains("c=i", handler.Urls[^1].Query);
        Assert.Contains("max_length=80", handler.Urls[^1].Query);
    }

    private sealed class StubHandler(Func<int, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public List<Uri> Urls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Urls.Add(request.RequestUri!);
            return Task.FromResult(respond(Calls));
        }
    }

    private sealed class Clock
    {
        public DateTimeOffset Now { get; private set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public void Advance(TimeSpan delta) => Now += delta;
    }
}
