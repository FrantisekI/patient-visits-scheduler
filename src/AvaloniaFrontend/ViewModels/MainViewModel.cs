using System;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels.Pages;
using PatientVisitsScheduler.Data;

namespace AvaloniaFrontend.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public LocalizationService L { get; }

    public LanguageOption[] Languages { get; } =
    [
        new("cs", "CZ - Čeština"),
        new("en", "EN - English")
    ];

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private LanguageOption? _selectedLanguage;

    private CancellationTokenSource? _calculationCancellation;

    public MainViewModel(LocalizationService localizer)
    {
        L = localizer;
        _selectedLanguage = Languages[0];
        _currentPage = new UploadViewModel(localizer);
    }

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (value is not null)
        {
            L.SwitchLanguage(value.CultureCode);
        }
    }

    /// <summary>
    /// Displays the indeterminate solver screen while a schedule is being calculated.
    /// </summary>
    public void ShowSolverRunning()
    {
        CurrentPage = new SolverRunningViewModel(L);
    }

    /// <summary>
    /// Starts a cancellable calculation, cancelling any older calculation first.
    /// </summary>
    public CancellationTokenSource StartCalculation()
    {
        CancelCalculation();
        _calculationCancellation = new CancellationTokenSource();
        return _calculationCancellation;
    }

    /// <summary>
    /// Requests that the currently running calculation stops.
    /// </summary>
    public void CancelCalculation()
    {
        _calculationCancellation?.Cancel();
    }

    /// <summary>
    /// Releases a completed calculation's cancellation resources.
    /// </summary>
    public void FinishCalculation(CancellationTokenSource cancellation)
    {
        if (ReferenceEquals(_calculationCancellation, cancellation))
        {
            _calculationCancellation = null;
        }

        cancellation.Dispose();
    }

    /// <summary>
    /// Returns to the workbook-selection screen without starting a calculation.
    /// </summary>
    public void ShowUpload()
    {
        CurrentPage = new UploadViewModel(L);
    }

    /// <summary>
    /// Displays the result of a completed schedule calculation.
    /// </summary>
    public void ShowResults(ScheduleResult result, string sourceWorkbookPath)
    {
        CurrentPage = result.IsFeasible
            ? new ResultsViewModel(L, result, sourceWorkbookPath)
            : new CalculationErrorViewModel(L);
    }

    /// <summary>
    /// Displays an error encountered while importing requirements or calculating a schedule.
    /// </summary>
    public void ShowCalculationError(Exception exception)
    {
        CurrentPage = new CalculationErrorViewModel(L, exception);
    }
}
