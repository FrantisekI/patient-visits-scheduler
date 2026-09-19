using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.ViewModels.Pages;
using AvaloniaFrontend.Views;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.UiInterface;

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

    private async void CalculateScheduleButton_OnClick(
        object? sender,
        Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not UploadViewModel uploadViewModel ||
            string.IsNullOrWhiteSpace(uploadViewModel.SelectedFilePath) ||
            TopLevel.GetTopLevel(this)?.DataContext is not MainViewModel mainViewModel)
        {
            return;
        }

        var filePath = uploadViewModel.SelectedFilePath;
        var calculationCancellation = mainViewModel.StartCalculation();
        
        mainViewModel.ShowSolverRunning();

        try
        {
            IProgress<ScheduleCalculationProgress> progress = new Progress<ScheduleCalculationProgress>();
            var result = await Task.Run(
                () => new ScheduleCalculationService().Calculate(
                    filePath, progress, calculationCancellation.Token));

            if (!calculationCancellation.IsCancellationRequested)
            {
                mainViewModel.ShowResults(result, filePath);
            }
        }
        catch (OperationCanceledException) when (calculationCancellation.IsCancellationRequested)
        {
            // The Cancel button already returned the user to the upload screen.
        }
        catch (Exception exception)
        {
            mainViewModel.ShowCalculationError(exception);
        }
        finally
        {
            mainViewModel.FinishCalculation(calculationCancellation);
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
