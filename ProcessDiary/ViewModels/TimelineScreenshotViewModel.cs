using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using ProcessDiary.Application.Timeline;
using ProcessDiary.Domain.Entities;
using ProcessDiary.Presentation;
using ProcessDiary.Services;

namespace ProcessDiary.ViewModels;

/// <summary>A screenshot on the timeline.</summary>
public sealed partial class TimelineScreenshotViewModel : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool IsPreviewed { get; set; }

    /// <summary>Initializes the view model.</summary>
    /// <param name="item">The screenshot with the state of its file.</param>
    /// <param name="entry">The session the screenshot belongs to.</param>
    /// <param name="strings">Resolves localized labels and units.</param>
    public TimelineScreenshotViewModel(TimelineScreenshot item, TimelineEntry entry, ILocalizedStrings strings)
    {
        Screenshot = item.Screenshot;
        FileExists = item.FileExists;
        ImageSource = item.FileExists ? new BitmapImage(new Uri(item.Screenshot.FilePath)) : null;
        CapturedText = item.Screenshot.CapturedAt.ToString("T", CultureInfo.CurrentUICulture);
        Details = CreateDetails(item, entry, strings);
    }

    /// <summary>Gets the stored screenshot.</summary>
    public Screenshot Screenshot { get; }

    /// <summary>Gets a value indicating whether the image file still exists.</summary>
    public bool FileExists { get; }

    /// <summary>Gets a value indicating whether the image file is missing.</summary>
    public bool IsMissing => !FileExists;

    /// <summary>Gets the image, or null when the file is missing.</summary>
    public ImageSource? ImageSource { get; }

    /// <summary>Gets the time of day the screenshot was taken.</summary>
    public string CapturedText { get; }

    /// <summary>Gets all known information about the screenshot and its application.</summary>
    public IReadOnlyList<ScreenshotDetail> Details { get; }

    private static List<ScreenshotDetail> CreateDetails(
        TimelineScreenshot item,
        TimelineEntry entry,
        ILocalizedStrings strings)
    {
        var screenshot = item.Screenshot;
        var session = entry.Session;
        var culture = CultureInfo.CurrentUICulture;
        var details = new List<ScreenshotDetail>
        {
            new(strings.Get("Timeline_DetailCaptured"), screenshot.CapturedAt.ToString("f", culture)),
            new(strings.Get("Timeline_DetailSize"), strings.Get("Format_Pixels", screenshot.Width, screenshot.Height)),
        };

        if (item.FileExists)
        {
            details.Add(new(
                strings.Get("Timeline_DetailFileSize"),
                FormatFileSize(new FileInfo(screenshot.FilePath).Length, strings)));
        }

        details.Add(new(strings.Get("Timeline_DetailFile"), screenshot.FilePath));
        details.Add(new(strings.Get("Timeline_DetailApplication"), session.ProcessName));
        details.Add(new(strings.Get("Timeline_DetailApplicationPath"), session.ExecutablePath));
        details.Add(new(strings.Get("Timeline_DetailWindowTitle"), session.WindowTitle));
        details.Add(new(strings.Get("Timeline_DetailSessionStarted"), session.StartedAt.ToString("f", culture)));
        details.Add(new(
            strings.Get("Timeline_DetailSessionEnded"),
            session.EndedAt is { } ended ? ended.ToString("f", culture) : strings.Get("Timeline_StillRunning")));
        details.Add(new(strings.Get("Timeline_DetailSessionLength"), DurationFormatter.Format(entry.Duration, strings)));
        return details;
    }

    private static string FormatFileSize(long bytes, ILocalizedStrings strings) => bytes switch
    {
        >= 1024 * 1024 => strings.Get("Format_SizeMegabytes", bytes / (1024.0 * 1024.0)),
        >= 1024 => strings.Get("Format_SizeKilobytes", bytes / 1024.0),
        _ => strings.Get("Format_SizeBytes", bytes),
    };
}
