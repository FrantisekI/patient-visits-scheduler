using CommunityToolkit.Mvvm.ComponentModel;
using AvaloniaFrontend.ViewModels.Pages;

namespace AvaloniaFrontend.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private ViewModelBase _currentPage;

    public MainViewModel()
    {
        _currentPage = new UploadViewModel();
    }
}