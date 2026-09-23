using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Presents the outcome returned by a completed scheduling calculation.
/// </summary>
public class ResultsViewModel : ViewModelBase, IDisposable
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
    public string ExportStrategyKey => _mainViewModel.SelectedOutputStrategy?.Key
        ?? throw new InvalidOperationException("No output strategy is selected.");
    public string? EditSourceWorkbookToolTip => CanEditSourceWorkbook
        ? null
        : L["UnsupportedWorkbookForEditing"];

    private readonly MainViewModel _mainViewModel;
    private readonly ExportStrategyRegistry _exportRegistry = new();

    private IScheduleExportStrategy ExportStrategy => _exportRegistry.GetStrategy(ExportStrategyKey);

    public ResultsViewModel(
        LocalizationService localizer,
        ScheduleResult result,
        string sourceWorkbookPath,
        MainViewModel mainViewModel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceWorkbookPath);

        L = localizer;
        Result = result;
        SourceWorkbookPath = sourceWorkbookPath;
        _mainViewModel = mainViewModel;
        _mainViewModel.PropertyChanged += MainViewModel_OnPropertyChanged;
    }

    public void Dispose() => _mainViewModel.PropertyChanged -= MainViewModel_OnPropertyChanged;

    private void MainViewModel_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.SelectedOutputStrategy))
        {
            return;
        }

        OnPropertyChanged(nameof(CanEditSourceWorkbook));
        OnPropertyChanged(nameof(CanDownloadSchedule));
        OnPropertyChanged(nameof(DownloadExtension));
        OnPropertyChanged(nameof(EditSourceWorkbookToolTip));
        OnPropertyChanged(nameof(ExportStrategyKey));
    }
}
