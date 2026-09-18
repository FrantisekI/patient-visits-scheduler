using Avalonia.Controls;
using AvaloniaFrontend.ViewModels.Pages;
using AvaloniaFrontend.Views;

namespace AvaloniaFrontend.Views.Pages;

public partial class UploadView : UserControl
{
    public UploadView()
    {
        InitializeComponent();
    }

    private void BrowseButtonView_OnFileSelected(object? sender, FileSelectedEventArgs e)
    {
        if (DataContext is UploadViewModel viewModel)
        {
            viewModel.SelectedFilePath = e.FilePath;
        }
    }
}
