using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using ProcessDiary.Application.Reports;
using ProcessDiary.Presentation;
using ProcessDiary.Services;

namespace ProcessDiary.ViewModels;

/// <summary>Shows how much time was spent per application or per category.</summary>
public sealed partial class StatisticsViewModel : ObservableObject
{
    private readonly IReportService _reports;
    private readonly IReportContextProvider _contextProvider;
    private readonly ILocalizedStrings _strings;
    private readonly ILogger<StatisticsViewModel> _logger;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool GroupByCategory { get; set; }

    [ObservableProperty]
    public partial string? Message { get; set; }

    [ObservableProperty]
    public partial string TotalText { get; set; } = string.Empty;

    /// <summary>Initializes the view model.</summary>
    /// <param name="reports">Builds the reports.</param>
    /// <param name="contextProvider">Resolves the period.</param>
    /// <param name="strings">Resolves localized labels and format patterns.</param>
    /// <param name="logger">The logger.</param>
    public StatisticsViewModel(
        IReportService reports,
        IReportContextProvider contextProvider,
        ILocalizedStrings strings,
        ILogger<StatisticsViewModel> logger)
    {
        _reports = reports;
        _contextProvider = contextProvider;
        _strings = strings;
        _logger = logger;
        Filter = new(strings);
    }

    /// <summary>Gets the period selection.</summary>
    public FilterViewModel Filter { get; }

    /// <summary>Gets the rows of the report, longest time first.</summary>
    public ObservableCollection<ReportEntryViewModel> Entries { get; } = [];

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
            var context = await _contextProvider.GetAsync(CancellationToken.None);
            var report = GroupByCategory
                ? await _reports.GetTimePerCategoryAsync(filter, context, CancellationToken.None)
                : await _reports.GetTimePerApplicationAsync(filter, context, CancellationToken.None);

            Entries.Clear();
            foreach (var entry in report.Entries)
            {
                Entries.Add(new ReportEntryViewModel(entry, _strings));
            }

            TotalText = _strings.Get("Statistics_Total", DurationFormatter.Format(report.Total, _strings));
            if (report.Entries.Count == 0)
            {
                Message = _strings.Get("Statistics_Empty");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Statistics could not be loaded");
            Message = _strings.Get("Statistics_LoadError");
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnGroupByCategoryChanged(bool value) => LoadCommand.Execute(null);
}
