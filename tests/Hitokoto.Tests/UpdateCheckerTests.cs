using Hitokoto.Core.Services;
using Xunit;

namespace Hitokoto.Tests;

public class UpdateCheckerTests
{
    [Theory]
    [InlineData("https://github.com/o/r/releases/tag/v0.2.0", "v0.2.0")]
    [InlineData("https://github.com/o/r/releases/tag/0.3.1/", "0.3.1")]
    [InlineData("https://github.com/o/r/releases/tag/v1.0.0?foo=bar", "v1.0.0")]
    [InlineData("https://github.com/o/r/releases/tag/v1.0.0#notes", "v1.0.0")]
    public void Parses_tag_from_final_release_url(string url, string expected) =>
        Assert.Equal(expected, UpdateChecker.ParseTag(url));

    [Theory]
    [InlineData("https://github.com/o/r/releases/latest")]
    [InlineData("https://github.com/o/r/releases")]
    [InlineData("https://github.com/o/r/releases/tag/")]
    public void Returns_null_when_no_tag_present(string url) =>
        Assert.Null(UpdateChecker.ParseTag(url));

    [Theory]
    [InlineData("v0.2.0", "0.1.0", true)]
    [InlineData("0.10.0", "0.9.9", true)]
    [InlineData("v0.1", "0.1.0", false)]
    [InlineData("v0.1.0", "0.1.0", false)]
    [InlineData("v0.0.9", "0.1.0", false)]
    [InlineData("v0.2.0-beta", "0.1.0", false)]
    [InlineData("not-a-version", "0.1.0", false)]
    public void Compares_release_tag_with_running_version(string tag, string current, bool expected) =>
        Assert.Equal(expected, UpdateChecker.IsNewer(tag, current));

    [Fact]
    public async Task CheckAsync_survives_network_failure()
    {
        using var http = new HttpClient(new FailingHandler());
        var checker = new UpdateChecker(http, "0.1.0");

        var result = await checker.CheckAsync();

        Assert.False(result.IsUpdateAvailable);
        Assert.Null(result.LatestVersion);
        Assert.Equal("0.1.0", result.CurrentVersion);
        Assert.Contains("github.com", result.ReleasesUrl);
    }

    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("offline");
    }
}
