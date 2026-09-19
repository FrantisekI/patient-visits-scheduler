using AvaloniaFrontend.Localization;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Provides the localized text for the screen displayed while the SAT solver is working.
/// </summary>
public class SolverRunningViewModel : ViewModelBase
{
    // TODO: When calculation-progress reporting is connected, map its stage enum
    // to localized status text here instead of passing display text from the solver layer.
    public LocalizationService L { get; }

    public SolverRunningViewModel(LocalizationService localizer)
    {
        L = localizer;
    }
}
