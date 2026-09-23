using System;
using AvaloniaFrontend.Localization;

namespace AvaloniaFrontend.ViewModels.Pages;

/// <summary>
/// Presents a calculation failure in a user-facing form.
/// </summary>
public class CalculationErrorViewModel : ViewModelBase
{
    public LocalizationService L { get; }
    public bool IsUnsolvable { get; }
    public string ErrorDetails { get; }
    public bool HasErrorDetails => !string.IsNullOrWhiteSpace(ErrorDetails);

    public CalculationErrorViewModel(LocalizationService localizer, Exception exception)
    {
        L = localizer;
        ErrorDetails = exception.Message;
    }

    public CalculationErrorViewModel(LocalizationService localizer)
    {
        L = localizer;
        IsUnsolvable = true;
        ErrorDetails = string.Empty;
    }
}
