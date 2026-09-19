using Avalonia.Controls;
using AvaloniaFrontend.ViewModels;

namespace AvaloniaFrontend.Views.Pages;

public partial class ResultsView : UserControl
{
    public ResultsView()
    {
        InitializeComponent();
    }

    private void ReturnToFileSelectionButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.ShowUpload();
        }
    }

}
