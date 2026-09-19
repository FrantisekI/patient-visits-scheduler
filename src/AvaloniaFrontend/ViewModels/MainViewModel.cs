using CommunityToolkit.Mvvm.ComponentModel;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels.Pages;

namespace AvaloniaFrontend.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public LocalizationService L { get; }

    public LanguageOption[] Languages { get; } =
    [
        new("cs", "CZ – Čeština"),
        new("en", "EN – English")
    ];

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private LanguageOption? _selectedLanguage;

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
}
