using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;

namespace AvaloniaFrontend.ViewModels.Pages;

public partial class UploadViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedFile))]
    [NotifyPropertyChangedFor(nameof(SelectedFileName))]
    private string? _selectedFilePath;

    public bool HasSelectedFile => !string.IsNullOrWhiteSpace(SelectedFilePath);

    public string SelectedFileName => HasSelectedFile
        ? Path.GetFileName(SelectedFilePath) ?? string.Empty
        : string.Empty;
}
