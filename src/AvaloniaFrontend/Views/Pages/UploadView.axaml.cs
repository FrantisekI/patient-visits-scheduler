using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.ViewModels.Pages;
using AvaloniaFrontend.Views;
using PatientVisitsScheduler.Excel;

namespace AvaloniaFrontend.Views.Pages;

public partial class UploadView : UserControl
{
    public UploadView()
    {
        InitializeComponent();
    }

    private void BrowseButtonView_OnFileSelected(object? sender, FileSelectedEventArgs e)
    {
        SelectFile(e.FilePath);
    }

    private void DropSurface_OnDragEnter(object? sender, DragEventArgs e)
    {
        if (sender is Border border && GetDroppedWorkbookPath(e) is not null)
        {
            border.Classes.Add("drag-over");
        }
    }

    private void DropSurface_OnDragLeave(object? sender, DragEventArgs e)
    {
        if (sender is Border border)
        {
            border.Classes.Remove("drag-over");
        }
    }

    private void DropSurface_OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = GetDroppedWorkbookPath(e) is not null
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void DropSurface_OnDrop(object? sender, DragEventArgs e)
    {
        if (sender is Border border)
        {
            border.Classes.Remove("drag-over");
        }

        if (GetDroppedWorkbookPath(e) is { } filePath)
        {
            SelectFile(filePath);
        }
    }

    private void SelectFile(string filePath)
    {
        if (DataContext is UploadViewModel viewModel)
        {
            viewModel.SelectedFilePath = filePath;
        }
    }

    private void CalculateScheduleButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.ShowSolverRunning();
        }
    }

    private static string? GetDroppedWorkbookPath(DragEventArgs e)
    {
        var file = e.DataTransfer.TryGetFiles()?.FirstOrDefault();
        if (file is null)
        {
            return null;
        }

        var path = file.Path.LocalPath;
        return ExcelFileTypes.IsSupported(path) ? path : null;
    }
}
