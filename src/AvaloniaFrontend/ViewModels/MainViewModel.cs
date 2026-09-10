using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaFrontend.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty] public partial string Greeting { get; set; } = "Welcome to Avalonia!";
}