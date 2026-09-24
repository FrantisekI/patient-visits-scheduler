using System;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using AvaloniaFrontend.Localization;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Provides the localized text for the screen displayed while the SAT solver is working.
/// </summary>
public partial class SolverRunningViewModel : ViewModelBase
{
    public LocalizationService L { get; }
    public TimeSpan SolverTimeLimit { get; }

    private readonly Stopwatch _elapsedTime = Stopwatch.StartNew();

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private string _elapsedTimeLabel;

    public SolverRunningViewModel(LocalizationService localizer, TimeSpan solverTimeLimit)
    {
        L = localizer;
        if (solverTimeLimit <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(solverTimeLimit));
        }

        SolverTimeLimit = solverTimeLimit;
        _elapsedTimeLabel = FormatTime(TimeSpan.Zero) + " / " + FormatTime(SolverTimeLimit);
    }

    /// <summary>
    /// Updates the time-limit progress indicator. The limit is captured in this
    /// view model when solving starts, so later settings changes do not affect it.
    /// </summary>
    public void UpdateProgress()
    {
        var elapsed = _elapsedTime.Elapsed;
        ProgressPercent = Math.Min(100, elapsed.TotalMilliseconds / SolverTimeLimit.TotalMilliseconds * 100);
        ElapsedTimeLabel = FormatTime(elapsed) + " / " + FormatTime(SolverTimeLimit);
    }

    private static string FormatTime(TimeSpan time) =>
        time.TotalHours >= 1
            ? time.ToString(@"h\:mm\:ss")
            : time.ToString(@"m\:ss");
}
