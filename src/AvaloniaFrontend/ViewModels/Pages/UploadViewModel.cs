using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaFrontend.ViewModels.Pages;

public partial class UploadViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _mockText = "Sem přetáhněte týdenní tabulku s požadavky (Drag & Drop Card Placeholder)";
}
