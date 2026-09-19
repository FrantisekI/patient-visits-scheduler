using AvaloniaFrontend.Localization;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Provides the localized text for the screen displayed while the SAT solver is working.
/// </summary>
public class SolverRunningViewModel : ViewModelBase
{
    public LocalizationService L { get; }

    public SolverRunningViewModel(LocalizationService localizer)
    {
        L = localizer;
    }
}
