using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.ViewModels.Pages;

namespace AvaloniaFrontend.Views;

public partial class BrowseButtonView : UserControl
{
    public event EventHandler<FileSelectedEventArgs>? FileSelected;

    private async void BrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;

        if (storageProvider is null)
            return;

        if (DataContext is not UploadViewModel { L: var localizer } ||
            TopLevel.GetTopLevel(this)?.DataContext is not MainViewModel mainViewModel ||
            mainViewModel.SelectedInputStrategy is not { } inputStrategy)
            return;

        var files = await storageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = localizer["FilePickerTitle"],
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType(localizer["RequirementsFiles"])
                    {
                        Patterns = inputStrategy.SupportedExtensions
                            .Select(extension => $"*{extension}")
                            .ToArray()
                    }
                }
            });

        if (files.Count == 0)
            return; // The user cancelled the picker.

        FileSelected?.Invoke(this, new FileSelectedEventArgs(files[0].Path.LocalPath));
    }

    public BrowseButtonView()
    {
        InitializeComponent();
    }
}

public sealed class FileSelectedEventArgs(string filePath) : EventArgs
{
    public string FilePath { get; } = filePath;
}
