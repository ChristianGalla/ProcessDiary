using ProcessDiary.Application.Updates;
using ProcessDiary.Domain.Abstractions;

namespace ProcessDiary.Tests;

public sealed class UpdateCheckServiceTests
{
    [Fact]
    public void DiarySettings_UpdateChecksAreEnabledByDefault()
    {
        var settings = new DiarySettings(
            @"C:\screenshots",
            CaptureMode.ActiveWindow,
            TimeSpan.FromMinutes(1),
            true,
            TimeSpan.FromSeconds(1));

        Assert.True(settings.CheckForUpdates);
    }

    [Fact]
    public void DiarySettings_OverlayAndCaptureBorderAreEnabledByDefault()
    {
        var settings = new DiarySettings(
            @"C:\screenshots",
            CaptureMode.ActiveWindow,
            TimeSpan.FromMinutes(1),
            true,
            TimeSpan.FromSeconds(1));

        Assert.True(settings.ShowRecordingOverlay);
        Assert.True(settings.ShowCaptureBorder);
    }

    [Fact]
    public void DiarySettings_OlderJsonDefaultsUpdateChecksToEnabled()
    {
        const string json = """
            {
              "ScreenshotFolder": "C:\\screenshots",
              "CaptureMode": 0,
              "CaptureInterval": "00:01:00",
              "CaptureOnActivityChange": true,
              "ForegroundPollInterval": "00:00:01"
            }
            """;

        DiarySettings? settings = System.Text.Json.JsonSerializer.Deserialize<DiarySettings>(json);

        Assert.NotNull(settings);
        Assert.True(settings.CheckForUpdates);
        Assert.True(settings.ShowRecordingOverlay);
        Assert.True(settings.ShowCaptureBorder);
    }

    [Theory]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("V2.0.0-beta.1", 2, 0, 0)]
    [InlineData("v3.4.5+build.42", 3, 4, 5)]
    public void ParseReleaseVersion_NormalizesGitHubTags(
        string tag,
        int major,
        int minor,
        int build)
    {
        Version actual = GitHubReleaseVersionParser.Parse(tag);

        Assert.Equal(new Version(major, minor, build), actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("v1.2")]
    public void ParseReleaseVersion_RejectsInvalidReleaseTags(string tag)
    {
        Assert.ThrowsAny<Exception>(() => GitHubReleaseVersionParser.Parse(tag));
    }
}
