using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels.Pages;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.FileReading;
using PatientVisitsScheduler.Infrastructure.Solving;

namespace AvaloniaFrontend.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public LocalizationService L { get; }

    public LanguageOption[] Languages { get; } =
    [
        new("cs", "CZ - Čeština"),
        new("en", "EN - English")
    ];

    /// <summary>
    /// The available strategies are read from the same registries used by the scheduler.
    /// They live for this application run only; persistence is deliberately left to a
    /// later settings-storage change.
    /// </summary>
    public IReadOnlyList<StrategyOption> InputStrategies { get; } = CreateOptions(
        new LoaderStrategyRegistry().GetAll(), strategy => strategy.SupportedExtensions);

    public IReadOnlyList<StrategyOption> OutputStrategies { get; } = CreateOptions(
        new ExportStrategyRegistry().GetAll(), strategy => strategy.SupportedEditExtensions);

    public IReadOnlyList<StrategyOption> SolvingStrategies { get; } = CreateOptions(
        new SolverStrategyRegistry().GetAll(), _ => []);

    public IReadOnlyList<SolverTimeLimitOption> SolverTimeLimitOptions { get; } =
    [
        new(TimeSpan.FromSeconds(30), "0.5 min"),
        new(TimeSpan.FromMinutes(1), "1 min"),
        new(TimeSpan.FromMinutes(2), "2 min"),
        new(TimeSpan.FromMinutes(4), "4 min"),
        new(TimeSpan.FromMinutes(8), "8 min"),
        new(TimeSpan.FromMinutes(16), "16 min"),
        new(TimeSpan.FromMinutes(30), "30 min")
    ];

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private LanguageOption? _selectedLanguage;

    [ObservableProperty]
    private StrategyOption? _selectedInputStrategy;

    [ObservableProperty]
    private StrategyOption? _selectedOutputStrategy;

    [ObservableProperty]
    private StrategyOption? _selectedSolvingStrategy;

    [ObservableProperty]
    private SolverTimeLimitOption? _selectedSolverTimeLimit;

    [ObservableProperty]
    private bool _isSettingsOpen;

    public string SettingsToggleGlyph => IsSettingsOpen ? "⌃" : "⌄";

    [ObservableProperty]
    private int _selectedSettingsTabIndex;

    private CancellationTokenSource? _calculationCancellation;

    public MainViewModel(LocalizationService localizer)
    {
        L = localizer;
        _selectedLanguage = Languages[0];
        _selectedInputStrategy = FindStrategy(InputStrategies, "basic-read");
        _selectedOutputStrategy = FindStrategy(OutputStrategies, "basic-dump");
        _selectedSolvingStrategy = FindStrategy(SolvingStrategies, "basic-nurse-patient-solver");
        _selectedSolverTimeLimit = SolverTimeLimitOptions[3];
        _currentPage = new UploadViewModel(localizer);
    }

    /// <summary>
    /// Checks a file against the currently selected input strategy. This is used by both
    /// the file picker and drag-and-drop, so database input is available when selected.
    /// </summary>
    public bool IsSupportedBySelectedInputStrategy(string filePath) =>
        SelectedInputStrategy is not null &&
        SelectedInputStrategy.SupportedExtensions.Contains(
            System.IO.Path.GetExtension(filePath), StringComparer.OrdinalIgnoreCase);

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    partial void OnIsSettingsOpenChanged(bool value) =>
        OnPropertyChanged(nameof(SettingsToggleGlyph));

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (value is not null)
        {
            L.SwitchLanguage(value.CultureCode);
        }
    }

    partial void OnSelectedInputStrategyChanged(StrategyOption? value)
    {
        if (CurrentPage is UploadViewModel uploadViewModel &&
            uploadViewModel.SelectedFilePath is { } filePath &&
            !IsSupportedBySelectedInputStrategy(filePath))
        {
            // Do not leave a now-incompatible file looking ready to calculate.
            uploadViewModel.SelectedFilePath = null;
        }
    }

    /// <summary>
    /// Displays the time-limit progress screen while a schedule is being calculated.
    /// </summary>
    public void ShowSolverRunning(TimeSpan solverTimeLimit)
    {
        SetCurrentPage(new SolverRunningViewModel(L, solverTimeLimit));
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
        SetCurrentPage(new UploadViewModel(L));
    }

    /// <summary>
    /// Displays the result of a completed schedule calculation.
    /// </summary>
    public void ShowResults(ScheduleResult result, string sourceWorkbookPath)
    {
        SetCurrentPage(result.IsFeasible
            ? new ResultsViewModel(L, result, sourceWorkbookPath, this)
            : new CalculationErrorViewModel(L));
    }

    /// <summary>
    /// Displays an error encountered while importing requirements or calculating a schedule.
    /// </summary>
    public void ShowCalculationError(Exception exception)
    {
        SetCurrentPage(new CalculationErrorViewModel(L, exception));
    }

    private void SetCurrentPage(ViewModelBase page)
    {
        if (CurrentPage is IDisposable disposable)
        {
            disposable.Dispose();
        }

        CurrentPage = page;
    }

    private static IReadOnlyList<StrategyOption> CreateOptions<TStrategy>(
        IEnumerable<TStrategy> strategies,
        Func<TStrategy, IReadOnlyList<string>> extensions)
        where TStrategy : PatientVisitsScheduler.Infrastructure.IStrategyType =>
        strategies
            .Select(strategy => new StrategyOption(
                strategy.Key,
                strategy.DisplayName,
                extensions(strategy)))
            .ToArray();

    private static StrategyOption FindStrategy(
        IReadOnlyList<StrategyOption> strategies,
        string key) =>
        strategies.Single(strategy => strategy.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
}
