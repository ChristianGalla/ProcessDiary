using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using ProcessDiary.Domain;
using ProcessDiary.Services;
using Windows.UI;

namespace ProcessDiary.Presentation;

/// <summary>Maps a recording state to localized text and colors for recording indicators.</summary>
public sealed class StatusPresentation
{
    private static readonly SolidColorBrush RecordingBrush = new(Color.FromArgb(255, 209, 52, 56));
    private static readonly SolidColorBrush PausedBrush = new(Color.FromArgb(255, 247, 181, 0));
    private static readonly SolidColorBrush DisabledBrush = new(Colors.Gray);
    private static readonly SolidColorBrush ErrorBrush = new(Color.FromArgb(255, 142, 0, 0));
    private readonly ILocalizedStrings _strings;

    /// <summary>Initializes the presenter.</summary>
    /// <param name="strings">Resolves localized status labels.</param>
    public StatusPresentation(ILocalizedStrings strings) => _strings = strings;

    /// <summary>Gets the localized text that describes a state.</summary>
    /// <param name="state">The recording state.</param>
    /// <returns>A localized, user-friendly description.</returns>
    public string GetText(RecordingState state) => state switch
    {
        RecordingState.Recording => _strings.Get("Status_Recording"),
        RecordingState.Paused => _strings.Get("Status_Paused"),
        RecordingState.Disabled => _strings.Get("Status_Disabled"),
        RecordingState.Error => _strings.Get("Status_Error"),
        _ => string.Empty
    };

    /// <summary>Gets the color of a state.</summary>
    /// <param name="state">The recording state.</param>
    /// <returns>A brush; red for recording, amber for paused, gray for disabled, dark red for an error.</returns>
    public static SolidColorBrush GetBrush(RecordingState state) => state switch
    {
        RecordingState.Recording => RecordingBrush,
        RecordingState.Paused => PausedBrush,
        RecordingState.Error => ErrorBrush,
        _ => DisabledBrush
    };

    /// <summary>Gets the localized label of the command that changes the state.</summary>
    /// <param name="state">The recording state.</param>
    /// <returns>The localized primary recording action.</returns>
    public string GetActionText(RecordingState state) => state switch
    {
        RecordingState.Recording => _strings.Get("Status_PauseAction"),
        RecordingState.Paused => _strings.Get("Status_ResumeAction"),
        RecordingState.Error => _strings.Get("Status_RetryAction"),
        _ => _strings.Get("Status_StartAction")
    };
}
