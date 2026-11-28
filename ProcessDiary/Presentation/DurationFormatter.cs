using ProcessDiary.Services;

namespace ProcessDiary.Presentation;

/// <summary>Formats durations for display.</summary>
public static class DurationFormatter
{
    /// <summary>Formats a duration with localized units.</summary>
    /// <param name="duration">The duration to format.</param>
    /// <param name="strings">Resolves and culture-formats the localized duration patterns.</param>
    /// <returns>The localized formatted text.</returns>
    public static string Format(TimeSpan duration, ILocalizedStrings strings)
    {
        if (duration.TotalHours >= 1)
        {
            return strings.Get("Format_DurationHours", (int)duration.TotalHours, duration.Minutes);
        }

        return duration.TotalMinutes >= 1
            ? strings.Get("Format_DurationMinutes", duration.Minutes, duration.Seconds)
            : strings.Get("Format_DurationSeconds", Math.Max(0, duration.Seconds));
    }
}
