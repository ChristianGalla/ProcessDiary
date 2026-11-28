using CommunityToolkit.Mvvm.ComponentModel;
using ProcessDiary.Domain.Reports;
using ProcessDiary.Services;

namespace ProcessDiary.ViewModels;

/// <summary>Lets the user choose the localized period shown by the timeline and statistics.</summary>
public sealed partial class FilterViewModel : ObservableObject
{
    private readonly ILocalizedStrings _strings;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowDate))]
    [NotifyPropertyChangedFor(nameof(ShowRange))]
    public partial FilterOption SelectedOption { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? SelectedDate { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial DateTimeOffset? FromDate { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial TimeSpan FromTime { get; set; } = TimeSpan.Zero;

    [ObservableProperty]
    public partial DateTimeOffset? ToDate { get; set; } = DateTimeOffset.Now.Date;

    [ObservableProperty]
    public partial TimeSpan ToTime { get; set; } = new(23, 59, 0);

    /// <summary>Initializes a localized period filter.</summary>
    /// <param name="strings">Resolves filter labels and validation messages.</param>
    public FilterViewModel(ILocalizedStrings strings)
    {
        _strings = strings;
        Options =
        [
            new(ReportFilterKind.Last24Hours, strings.Get("Filter_Last24Hours")),
            new(ReportFilterKind.Day, strings.Get("Filter_Day")),
            new(ReportFilterKind.Week, strings.Get("Filter_Week")),
            new(ReportFilterKind.SinceStartOfRecording, strings.Get("Filter_SinceRecordingStart")),
            new(ReportFilterKind.SinceStartOfProcessDiaryRecording, strings.Get("Filter_SinceSessionStart")),
            new(ReportFilterKind.Between, strings.Get("Filter_Between"))
        ];
        SelectedOption = Options[0];
    }

    /// <summary>Gets the selectable periods.</summary>
    public IReadOnlyList<FilterOption> Options { get; }

    /// <summary>Gets a value indicating whether a single date must be chosen.</summary>
    public bool ShowDate => SelectedOption.Kind is ReportFilterKind.Day or ReportFilterKind.Week;

    /// <summary>Gets a value indicating whether a start and an end must be chosen.</summary>
    public bool ShowRange => SelectedOption.Kind == ReportFilterKind.Between;

    /// <summary>Creates the report filter described by the current choices.</summary>
    /// <param name="filter">The filter when the choices are valid.</param>
    /// <param name="error">A message for the user when the choices are not valid.</param>
    /// <returns>True when a filter could be created.</returns>
    public bool TryCreateFilter(out ReportFilter filter, out string? error)
    {
        filter = ReportFilter.Last24Hours();
        error = null;

        switch (SelectedOption.Kind)
        {
            case ReportFilterKind.Day:
            case ReportFilterKind.Week:
                if (SelectedDate is not { } date)
                {
                    error = _strings.Get("Filter_DateRequired");
                    return false;
                }

                var day = DateOnly.FromDateTime(date.Date);
                filter = SelectedOption.Kind == ReportFilterKind.Day ? ReportFilter.Day(day) : ReportFilter.Week(day);
                return true;

            case ReportFilterKind.Between:
                if (FromDate is not { } from || ToDate is not { } to)
                {
                    error = _strings.Get("Filter_RangeRequired");
                    return false;
                }

                var start = ToLocal(from, FromTime);
                var end = ToLocal(to, ToTime);
                if (end < start)
                {
                    error = _strings.Get("Filter_RangeReversed");
                    return false;
                }

                filter = ReportFilter.Between(start, end);
                return true;

            case ReportFilterKind.SinceStartOfRecording:
                filter = ReportFilter.SinceStartOfRecording();
                return true;

            case ReportFilterKind.SinceStartOfProcessDiaryRecording:
                filter = ReportFilter.SinceStartOfProcessDiaryRecording();
                return true;

            default:
                filter = ReportFilter.Last24Hours();
                return true;
        }
    }

    private static DateTimeOffset ToLocal(DateTimeOffset date, TimeSpan time) =>
        new(DateTime.SpecifyKind(date.Date + time, DateTimeKind.Unspecified));
}
