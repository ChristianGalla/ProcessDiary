using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using ProcessDiary.Application.Privacy;
using ProcessDiary.Application.Timeline;
using ProcessDiary.Presentation;
using ProcessDiary.Services;

namespace ProcessDiary.ViewModels;

/// <summary>Shows the sessions and screenshots of a period and lets the user delete some of them.</summary>
public sealed partial class TimelineViewModel : ObservableObject
{
    private readonly ITimelineService _timeline;
    private readonly IDataManagementService _data;
    private readonly IDialogService _dialogs;
    private readonly IFileLauncherService _launcher;
    private readonly ILocalizedStrings _strings;
    private readonly ILogger<TimelineViewModel> _logger;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial string? Message { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool HasLoaded { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreview))]
    public partial TimelineScreenshotViewModel? PreviewScreenshot { get; set; }

    /// <summary>Gets a value indicating whether a screenshot is shown in the side panel.</summary>
    public bool HasPreview => PreviewScreenshot is not null;

    partial void OnPreviewScreenshotChanged(TimelineScreenshotViewModel? oldValue, TimelineScreenshotViewModel? newValue)
    {
        oldValue?.IsPreviewed = false;
        newValue?.IsPreviewed = true;
    }

    /// <summary>Initializes the view model.</summary>
    /// <param name="timeline">Source of the timeline.</param>
    /// <param name="data">Deletes sessions and screenshots.</param>
    /// <param name="dialogs">Asks for confirmation before deleting.</param>
    /// <param name="launcher">Opens screenshot files and their location.</param>
    /// <param name="strings">Resolves localized messages and formats.</param>
    /// <param name="logger">The logger.</param>
    public TimelineViewModel(
        ITimelineService timeline,
        IDataManagementService data,
        IDialogService dialogs,
        IFileLauncherService launcher,
        ILocalizedStrings strings,
        ILogger<TimelineViewModel> logger)
    {
        _timeline = timeline;
        _data = data;
        _dialogs = dialogs;
        _launcher = launcher;
        _strings = strings;
        _logger = logger;
        Filter = new(strings);
        Sessions.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>Gets the period selection.</summary>
    public FilterViewModel Filter { get; }

    /// <summary>Gets the sessions of the chosen period, newest first.</summary>
    public ObservableCollection<TimelineSessionViewModel> Sessions { get; } = [];

    /// <summary>Gets a value indicating whether a loaded period contains no activity.</summary>
    public bool IsEmpty => HasLoaded && Sessions.Count == 0;

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (!Filter.TryCreateFilter(out var filter, out var error))
        {
            Message = error;
            return;
        }

        IsLoading = true;
        Message = null;
        try
        {
            var timeline = await _timeline.GetTimelineAsync(filter, CancellationToken.None);
            Sessions.Clear();
            PreviewScreenshot = null;
            foreach (var entry in timeline.Entries)
            {
                Sessions.Add(new TimelineSessionViewModel(entry, _strings));
            }

            HasLoaded = true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Timeline could not be loaded");
            Message = _strings.Get("Timeline_LoadError");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task DeletePreviewAsync()
    {
        if (PreviewScreenshot is not { } shot)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            _strings.Get("Timeline_DeleteScreenshotTitle"),
            _strings.Get("Timeline_DeleteScreenshotMessage"),
            _strings.Get("Timeline_DeleteConfirm"));
        if (!confirmed)
        {
            return;
        }

        string result;
        try
        {
            await _data.DeleteScreenshotsAsync([shot.Screenshot], CancellationToken.None);
            result = _strings.Get("Timeline_DeleteScreenshotSuccess");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Screenshot could not be deleted");
            result = _strings.Get("Timeline_DeleteScreenshotError");
        }

        await LoadAsync();
        Message = result;
    }

    [RelayCommand]
    private void ClosePreview() => PreviewScreenshot = null;

    [RelayCommand]
    private void OpenPreviewImage()
    {
        if (PreviewScreenshot is { } shot && !_launcher.OpenFile(shot.Screenshot.FilePath))
        {
            Message = _strings.Get("Timeline_OpenImageError");
        }
    }

    [RelayCommand]
    private void ShowPreviewInFolder()
    {
        if (PreviewScreenshot is { } shot && !_launcher.ShowInFolder(shot.Screenshot.FilePath))
        {
            Message = _strings.Get("Timeline_OpenLocationError");
        }
    }

    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        var sessions = Sessions.Where(s => s.IsSelected).ToList();
        var screenshots = Sessions
            .Where(s => !s.IsSelected)
            .SelectMany(s => s.Screenshots)
            .Where(s => s.IsSelected)
            .Select(s => s.Screenshot)
            .ToList();

        if (sessions.Count == 0 && screenshots.Count == 0)
        {
            Message = _strings.Get("Timeline_SelectItemsPrompt");
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            _strings.Get("Timeline_DeleteSelectedTitle"),
            _strings.Get("Timeline_DeleteSelectedMessage", sessions.Count, screenshots.Count),
            _strings.Get("Timeline_DeleteConfirm"));
        if (!confirmed)
        {
            return;
        }

        string result;
        try
        {
            await _data.DeleteScreenshotsAsync(screenshots, CancellationToken.None);
            await _data.DeleteSessionsAsync(sessions.Select(s => s.Id).ToList(), CancellationToken.None);
            result = _strings.Get("Timeline_DeleteSelectedSuccess");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Selected items could not be deleted");
            result = _strings.Get("Timeline_DeleteSelectedError");
        }

        await LoadAsync();
        Message = result;
    }
}
