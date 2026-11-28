using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Toolkit.Uwp.Notifications;
using Octokit;
using ProcessDiary.Application.Updates;
using ProcessDiary.Domain.Abstractions;

namespace ProcessDiary.Services;

/// <summary>Checks GitHub for newer ProcessDiary releases in unpackaged builds.</summary>
public sealed class UpdateCheckService
{
    private const string Owner = "ChristianGalla";
    private const string Repository = "ProcessDiary";

    private readonly IGitHubClient _gitHubClient;
    private readonly IDiarySettingsProvider _settings;
    private readonly IPackageIdentityService _packageIdentity;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILocalizedStrings _strings;
    private readonly ILogger<UpdateCheckService> _logger;

    /// <summary>Initializes the update checker.</summary>
    /// <param name="gitHubClient">The client used to query GitHub releases.</param>
    /// <param name="settings">Provides the current update-check preference.</param>
    /// <param name="packageIdentity">Identifies whether the app has package identity.</param>
    /// <param name="dispatcher">Dispatches notification work to the UI thread.</param>
    /// <param name="strings">Resolves localized update notification text.</param>
    /// <param name="logger">Logs update-check results and failures.</param>
    public UpdateCheckService(
        IGitHubClient gitHubClient,
        IDiarySettingsProvider settings,
        IPackageIdentityService packageIdentity,
        IUiDispatcher dispatcher,
        ILocalizedStrings strings,
        ILogger<UpdateCheckService> logger)
    {
        _gitHubClient = gitHubClient;
        _settings = settings;
        _packageIdentity = packageIdentity;
        _dispatcher = dispatcher;
        _strings = strings;
        _logger = logger;
    }

    /// <summary>Starts the update check on a dedicated low-priority background thread.</summary>
    public Task CheckAsync() => Task.Factory.StartNew(
        CheckOnBackgroundThread,
        CancellationToken.None,
        TaskCreationOptions.LongRunning,
        TaskScheduler.Default);

    private void CheckOnBackgroundThread()
    {
        Thread.CurrentThread.Priority = ThreadPriority.Lowest;

        if (_packageIdentity.IsPackaged || !_settings.Current.CheckForUpdates)
        {
            return;
        }

        try
        {
            Release latestRelease = _gitHubClient.Repository.Release
                .GetLatest(Owner, Repository)
                .GetAwaiter()
                .GetResult();
            Version latestVersion = GitHubReleaseVersionParser.Parse(latestRelease.TagName);
            Version currentVersion = GetCurrentVersion();

            if (latestVersion <= currentVersion)
            {
                _logger.LogInformation(
                    "ProcessDiary {CurrentVersion} is up to date; latest GitHub release is {LatestVersion}",
                    currentVersion,
                    latestVersion);
                return;
            }

            if (!_settings.Current.CheckForUpdates)
            {
                _logger.LogInformation("ProcessDiary update notification skipped because update checks were disabled");
                return;
            }

            _dispatcher.Post(() => ShowUpdateNotification(latestRelease, latestVersion, currentVersion));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not check GitHub for ProcessDiary updates");
        }
    }

    private void ShowUpdateNotification(Release latestRelease, Version latestVersion, Version currentVersion)
    {
        try
        {
            new ToastContentBuilder()
                .AddText(_strings.Get("Update_AvailableTitle"), AdaptiveTextStyle.Title)
                .AddText(_strings.Get("Update_AvailableMessage", latestVersion, currentVersion))
                .AddButton(_strings.Get("Update_ViewRelease"), ToastActivationType.Protocol, latestRelease.HtmlUrl)
                .Show();

            _logger.LogInformation(
                "Notified about ProcessDiary update {LatestVersion}; current version is {CurrentVersion}",
                latestVersion,
                currentVersion);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not show the ProcessDiary update notification");
        }
    }

    private static Version GetCurrentVersion()
    {
        Version version = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version();
        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }

    }
