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
        ErrorDetails = exception.Message;
    }
}
