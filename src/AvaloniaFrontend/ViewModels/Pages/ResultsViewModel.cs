using System;
using System.Collections.Generic;
using AvaloniaFrontend.Localization;
using PatientVisitsScheduler.Data;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Presents the outcome returned by a completed scheduling calculation.
/// </summary>
public class ResultsViewModel : ViewModelBase
{
    public LocalizationService L { get; }
    public ScheduleResult Result { get; }
    public string SourceWorkbookPath { get; }

    public bool IsFeasible => Result.IsFeasible;
    public int VisitCount => Result.Visits.Count;
    public IReadOnlyList<ScheduleIssue> Issues => Result.Issues;
    public bool HasIssues => Issues.Count > 0;

    public ResultsViewModel(
        LocalizationService localizer,
        ScheduleResult result,
        string sourceWorkbookPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWorkbookPath);

        L = localizer;
        Result = result;
        SourceWorkbookPath = sourceWorkbookPath;
    }
}
