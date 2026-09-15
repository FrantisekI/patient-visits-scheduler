using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;

namespace AvaloniaFrontend;

public partial class BrowseButtonView : UserControl
{
    private async void BrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;

        if (storageProvider is null)
            return;

        var files = await storageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Vyberte tabulku s požadavky",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Excel workbooks")
                    {
                        Patterns = new[] { "*.xlsx", "*.xls" }
                    }
                }
            });

        if (files.Count == 0)
            return; // The user cancelled the picker.

        string path = files[0].Path.LocalPath;

        // For now, this confirms it worked:
        System.Diagnostics.Debug.WriteLine(path);
    }

    public BrowseButtonView()
    {
        InitializeComponent();
    }
}