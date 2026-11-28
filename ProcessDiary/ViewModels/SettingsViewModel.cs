using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using ProcessDiary.Application.Privacy;
using ProcessDiary.Domain.Abstractions;
using ProcessDiary.Services;
using System.ComponentModel;

namespace ProcessDiary.ViewModels;

/// <summary>Edits the settings and offers the privacy actions.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private static readonly IReadOnlyList<CaptureModeOption> AllModes =
    [
        new(CaptureMode.ActiveWindow, "Active window"),
        new(CaptureMode.WholeDesktop, "Whole desktop")
    ];

    private static readonly IReadOnlyList<OverlayCornerOption> AllOverlayCorners =
    [
        new(OverlayCorner.TopLeft, "Top left"),
        new(OverlayCorner.TopRight, "Top right"),
        new(OverlayCorner.BottomLeft, "Bottom left"),
        new(OverlayCorner.BottomRight, "Bottom right")
    ];

    private readonly IDiarySettingsStore _store;
    private readonly IDataManagementService _data;
    private readonly IFolderPickerService _folderPicker;
    private readonly IDialogService _dialogs;
    private readonly IStartupRegistrationService _startupRegistration;
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private bool _loading;

    [ObservableProperty]
    public partial string ScreenshotFolder { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double IntervalSeconds { get; set; }

    [ObservableProperty]
    public partial CaptureModeOption SelectedMode { get; set; } = AllModes[0];

    [ObservableProperty]
    public partial bool CaptureOnActivityChange { get; set; }

    [ObservableProperty]
    public partial bool ShowRecordingOverlay { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowCaptureBorder { get; set; } = true;

    private OverlayCornerOption _selectedOverlayCorner = AllOverlayCorners[1];
    private double _overlayHorizontalMargin = 16;
    private double _overlayVerticalMargin = 30;

    /// <summary>Gets or sets the selected indicator corner.</summary>
    public OverlayCornerOption SelectedOverlayCorner
    {
        get => _selectedOverlayCorner;
        set
        {
            if (SetProperty(ref _selectedOverlayCorner, value))
            {
                QueueSave();
            }
        }
    }

    /// <summary>Gets or sets the horizontal indicator margin.</summary>
    public double OverlayHorizontalMargin
    {
        get => _overlayHorizontalMargin;
        set
        {
            if (SetProperty(ref _overlayHorizontalMargin, value))
            {
                QueueSave();
            }
        }
    }

    /// <summary>Gets or sets the vertical indicator margin.</summary>
    public double OverlayVerticalMargin
    {
        get => _overlayVerticalMargin;
        set
        {
            if (SetProperty(ref _overlayVerticalMargin, value))
            {
                QueueSave();
            }
        }
    }

    [ObservableProperty]
    public partial bool RetentionEnabled { get; set; }

    [ObservableProperty]
    public partial double RetentionDays { get; set; } = 30;

    [ObservableProperty]
    public partial bool StartAutomatically { get; set; }

    private bool _isStartupStateLoading;
    private bool _canChangeStartup;

    /// <summary>Gets whether the automatic startup state is still being loaded.</summary>
    public bool IsStartupStateLoading
    {
        get => _isStartupStateLoading;
        private set => SetProperty(ref _isStartupStateLoading, value);
    }

    /// <summary>Gets whether the automatic startup toggle can currently be changed.</summary>
    public bool CanChangeStartup
    {
        get => _canChangeStartup;
        private set => SetProperty(ref _canChangeStartup, value);
    }

    [ObservableProperty]
    public partial bool StartInBackground { get; set; }

    [ObservableProperty]
    public partial bool CheckForUpdates { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScreenshotFolderErrorVisibility))]
    public partial string? ScreenshotFolderError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CaptureIntervalErrorVisibility))]
    public partial string? CaptureIntervalError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OverlayHorizontalMarginErrorVisibility))]
    public partial string? OverlayHorizontalMarginError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OverlayVerticalMarginErrorVisibility))]
    public partial string? OverlayVerticalMarginError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RetentionDaysErrorVisibility))]
    public partial string? RetentionDaysError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DeleteMessageVisibility))]
    public partial string? DeleteMessage { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DeleteErrorVisibility))]
    public partial string? DeleteError { get; set; }

    public Visibility ScreenshotFolderErrorVisibility =>
        string.IsNullOrWhiteSpace(ScreenshotFolderError) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility CaptureIntervalErrorVisibility =>
        string.IsNullOrWhiteSpace(CaptureIntervalError) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility OverlayHorizontalMarginErrorVisibility =>
        string.IsNullOrWhiteSpace(OverlayHorizontalMarginError) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility OverlayVerticalMarginErrorVisibility =>
        string.IsNullOrWhiteSpace(OverlayVerticalMarginError) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility RetentionDaysErrorVisibility =>
        string.IsNullOrWhiteSpace(RetentionDaysError) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility DeleteMessageVisibility =>
        string.IsNullOrWhiteSpace(DeleteMessage) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility DeleteErrorVisibility =>
        string.IsNullOrWhiteSpace(DeleteError) ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Initializes the view model and loads the current settings.</summary>
    /// <param name="store">Stores the settings.</param>
    /// <param name="data">Deletes recorded data.</param>
    /// <param name="folderPicker">Lets the user choose the screenshot folder.</param>
    /// <param name="dialogs">Asks for confirmation before deleting.</param>
    /// <param name="startupRegistration">Registers automatic startup for the current user.</param>
    /// <param name="logger">The logger.</param>
    public SettingsViewModel(
        IDiarySettingsStore store,
        IDataManagementService data,
        IFolderPickerService folderPicker,
        IDialogService dialogs,
        IStartupRegistrationService startupRegistration,
        ILogger<SettingsViewModel> logger)
    {
        _store = store;
        _data = data;
        _folderPicker = folderPicker;
        _dialogs = dialogs;
        _startupRegistration = startupRegistration;
        _logger = logger;
        _startupRegistration.PropertyChanged += OnStartupRegistrationChanged;
        Reload();
    }

    /// <summary>Gets the selectable capture modes.</summary>
    public IReadOnlyList<CaptureModeOption> Modes => AllModes;

    /// <summary>Gets the selectable overlay corners.</summary>
    public IReadOnlyList<OverlayCornerOption> OverlayCorners => AllOverlayCorners;

    /// <summary>Shows the stored settings.</summary>
    public void Reload()
    {
        var current = _store.Current;
        _loading = true;
        try
        {
            ScreenshotFolder = current.ScreenshotFolder;
            IntervalSeconds = current.CaptureInterval.TotalSeconds;
            SelectedMode = AllModes.First(m => m.Mode == current.CaptureMode);
            CaptureOnActivityChange = current.CaptureOnActivityChange;
            ShowRecordingOverlay = current.ShowRecordingOverlay;
            ShowCaptureBorder = current.ShowCaptureBorder;
            SelectedOverlayCorner = AllOverlayCorners.First(c => c.Corner == current.OverlayCorner);
            OverlayHorizontalMargin = current.OverlayHorizontalMargin;
            OverlayVerticalMargin = current.OverlayVerticalMargin;
            RetentionEnabled = current.RetentionDays is not null;
            RetentionDays = current.RetentionDays ?? 30;
            StartAutomatically = _startupRegistration.IsEnabled == true;
            IsStartupStateLoading = _startupRegistration.IsEnabled is null;
            CanChangeStartup = _startupRegistration.IsEnabled is not null;
            StartInBackground = current.StartInBackground;
            CheckForUpdates = current.CheckForUpdates;
            ScreenshotFolderError = null;
            CaptureIntervalError = null;
            OverlayHorizontalMarginError = null;
            OverlayVerticalMarginError = null;
            RetentionDaysError = null;
        }
        finally
        {
            _loading = false;
        }
    }

    partial void OnScreenshotFolderChanged(string value) => QueueSave();

    partial void OnIntervalSecondsChanged(double value) => QueueSave();

    partial void OnSelectedModeChanged(CaptureModeOption value) => QueueSave();

    partial void OnCaptureOnActivityChangeChanged(bool value) => QueueSave();

    partial void OnShowRecordingOverlayChanged(bool value) => QueueSave();

    partial void OnShowCaptureBorderChanged(bool value) => QueueSave();

    partial void OnRetentionEnabledChanged(bool value) => QueueSave();

    partial void OnRetentionDaysChanged(double value) => QueueSave();

    partial void OnStartAutomaticallyChanged(bool value) => QueueSave();

    partial void OnStartInBackgroundChanged(bool value) => QueueSave();

    partial void OnCheckForUpdatesChanged(bool value) => QueueSave();

    private void OnStartupRegistrationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IStartupRegistrationService.IsEnabled))
        {
            return;
        }

        var loading = _loading;
        _loading = true;
        try
        {
            StartAutomatically = _startupRegistration.IsEnabled == true;
            IsStartupStateLoading = _startupRegistration.IsEnabled is null;
            CanChangeStartup = _startupRegistration.IsEnabled is not null;
        }
        finally
        {
            _loading = loading;
        }
    }

    private void QueueSave()
    {
        if (!_loading)
        {
            _ = SaveAsync();
        }
    }

    [RelayCommand]
    private async Task BrowseAsync()
    {
        if (await _folderPicker.PickFolderAsync() is { } folder)
        {
            ScreenshotFolder = folder;
        }
    }

    private async Task SaveAsync()
    {
        await _saveGate.WaitAsync();
        try
        {
            await SaveCoreAsync();
        }
        finally
        {
            _saveGate.Release();
        }
    }

    private async Task SaveCoreAsync()
    {
        ScreenshotFolderError = null;
        CaptureIntervalError = null;
        RetentionDaysError = null;
        OverlayHorizontalMarginError = null;
        OverlayVerticalMarginError = null;

        if (!Path.IsPathRooted(ScreenshotFolder))
        {
            ScreenshotFolderError = "Choose a full folder path for the screenshots.";
            return;
        }

        if (double.IsNaN(IntervalSeconds) || IntervalSeconds < 5)
        {
            CaptureIntervalError = "The screenshot interval must be at least 5 seconds.";
            return;
        }

        if (RetentionEnabled && (double.IsNaN(RetentionDays) || RetentionDays < 1))
        {
            RetentionDaysError = "Keep data for at least 1 day.";
            return;
        }

        if (!double.IsFinite(OverlayHorizontalMargin) || OverlayHorizontalMargin < 0)
        {
            OverlayHorizontalMarginError = "The horizontal margin cannot be negative.";
            return;
        }

        if (!double.IsFinite(OverlayVerticalMargin) || OverlayVerticalMargin < 0)
        {
            OverlayVerticalMarginError = "The vertical margin cannot be negative.";
            return;
        }

        var previousSettings = _store.Current;
        var settings = previousSettings with
        {
            ScreenshotFolder = ScreenshotFolder,
            CaptureMode = SelectedMode.Mode,
            CaptureInterval = TimeSpan.FromSeconds(IntervalSeconds),
            CaptureOnActivityChange = CaptureOnActivityChange,
            RetentionDays = RetentionEnabled ? (int)RetentionDays : null,
            OverlayCorner = SelectedOverlayCorner.Corner,
            OverlayHorizontalMargin = OverlayHorizontalMargin,
            OverlayVerticalMargin = OverlayVerticalMargin,
            StartInBackground = StartInBackground,
            CheckForUpdates = CheckForUpdates,
            ShowRecordingOverlay = ShowRecordingOverlay,
            ShowCaptureBorder = ShowCaptureBorder
        };

        try
        {
            if (StartAutomatically != _startupRegistration.IsEnabled)
            {
                await _startupRegistration.SetEnabledAsync(StartAutomatically, CancellationToken.None);
            }

            await _store.SaveAsync(settings, CancellationToken.None);
            if (settings.RetentionDays != previousSettings.RetentionDays)
            {
                await _data.ApplyRetentionAsync(CancellationToken.None);
            }

        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Settings could not be saved");
            await _dialogs.ShowErrorAsync(
                "Settings could not be saved",
                "The settings could not be saved. Please try again.");
        }
    }

    [RelayCommand]
    private async Task DeleteAllAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete all data?",
            "All sessions and screenshots, including the image files, will be deleted permanently.",
            "Delete everything");
        DeleteMessage = null;
        DeleteError = null;
        if (!confirmed)
        {
            return;
        }

        try
        {
            await _data.DeleteAllAsync(CancellationToken.None);
            DeleteMessage = "All data was deleted.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Data could not be deleted");
            DeleteError = "Some data could not be deleted.";
        }
    }
}
