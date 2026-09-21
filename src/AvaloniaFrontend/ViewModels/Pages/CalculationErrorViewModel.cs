using System;
using AvaloniaFrontend.Localization;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Presents a calculation failure in a user-facing form.
/// </summary>
public class CalculationErrorViewModel : ViewModelBase
{
    public LocalizationService L { get; }
    public string ErrorDetails { get; }

    public CalculationErrorViewModel(LocalizationService localizer, Exception exception)
    {
        L = localizer;
        // ToString includes the inner exception and stack trace. The message alone
        // hides the native-library failure that is needed to diagnose solver errors.
        ErrorDetails = exception.ToString();
    }
}
