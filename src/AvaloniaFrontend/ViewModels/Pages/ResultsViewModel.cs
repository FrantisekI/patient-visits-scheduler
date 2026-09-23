using System;
using System.Collections.Generic;
using System.IO;
using AvaloniaFrontend.Localization;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;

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
    public bool IsFullySatisfied => IsFeasible && !HasIssues;
    public bool IsSuboptimal => IsFeasible && HasIssues;
    public bool CanEditSourceWorkbook => ExportStrategy.SupportedEditExtensions.Contains(
        Path.GetExtension(SourceWorkbookPath), StringComparer.OrdinalIgnoreCase);
    public bool CanDownloadSchedule => ExportStrategy.DefaultCreateExtension is not null;
    public string? DownloadExtension => ExportStrategy.DefaultCreateExtension;
    public string? EditSourceWorkbookToolTip => CanEditSourceWorkbook
        ? null
        : L["UnsupportedWorkbookForEditing"];

    private IScheduleExportStrategy ExportStrategy { get; }

    public ResultsViewModel(
        LocalizationService localizer,
        ScheduleResult result,
        string sourceWorkbookPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWorkbookPath);

        L = localizer;
        Result = result;
        SourceWorkbookPath = sourceWorkbookPath;
        ExportStrategy = new ExportStrategyRegistry().GetStrategy("basic-dump");
    }
}
