using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using ProcessDiary.Application.Timeline;
using ProcessDiary.Presentation;
using ProcessDiary.Services;

namespace ProcessDiary.ViewModels;

/// <summary>A session on the timeline with its screenshots.</summary>
public sealed partial class TimelineSessionViewModel : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>Initializes the view model.</summary>
    /// <param name="entry">The timeline entry to show.</param>
    /// <param name="strings">Resolves localized labels and culture-aware formats.</param>
    public TimelineSessionViewModel(TimelineEntry entry, ILocalizedStrings strings)
    {
        Id = entry.Session.Id;
        ApplicationName = entry.Session.ProcessName;
        WindowTitle = entry.Session.WindowTitle;
        var culture = CultureInfo.CurrentUICulture;
        var end = entry.Session.EndedAt is { } ended
            ? ended.ToString("T", culture)
            : strings.Get("Timeline_Now");
        TimeText = strings.Get(
            "Timeline_SessionRangeFormat",
            entry.Session.StartedAt.ToString("g", culture),
            end);
        DurationText = DurationFormatter.Format(entry.Duration, strings);
        Screenshots = entry.Screenshots.Select(s => new TimelineScreenshotViewModel(s, entry, strings)).ToList();
    }

    /// <summary>Gets the identifier of the session.</summary>
    public Guid Id { get; }

    /// <summary>Gets the name of the application.</summary>
    public string ApplicationName { get; }

    /// <summary>Gets the window title at the start of the session.</summary>
    public string WindowTitle { get; }

    /// <summary>Gets the start and end of the session.</summary>
    public string TimeText { get; }

    /// <summary>Gets the length of the session.</summary>
    public string DurationText { get; }

    /// <summary>Gets the screenshots taken during the session.</summary>
    public IReadOnlyList<TimelineScreenshotViewModel> Screenshots { get; }
}
