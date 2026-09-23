using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.ViewModels.Pages;
using PatientVisitsScheduler.Infrastructure.FileManagement;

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

    private async void DownloadScheduleButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not ResultsViewModel viewModel ||
            !viewModel.CanDownloadSchedule ||
            viewModel.DownloadExtension is not { } extension ||
            TopLevel.GetTopLevel(this)?.StorageProvider is not { } storageProvider)
        {
            return;
        }

        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = viewModel.L["DownloadSchedule"],
            SuggestedFileName = $"schedule{extension}",
            FileTypeChoices =
            [
                new FilePickerFileType(viewModel.L["ScheduleExportFiles"])
                {
                    Patterns = [$"*{extension}"]
                }
            ]
        });

        if (file is null)
        {
            return;
        }

        await ExportAsync(
            () => new ScheduleFileManager(file.Path.LocalPath).CreateFileWithSchedule(
                viewModel.Result,
                viewModel.ExportStrategyKey));
    }

    private async void SaveToExistingWorkbookButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not ResultsViewModel viewModel || !viewModel.CanEditSourceWorkbook)
        {
            return;
        }

        await ExportAsync(
            () => new ScheduleFileManager(viewModel.SourceWorkbookPath).ExportSchedule(
                viewModel.Result,
                viewModel.ExportStrategyKey));
    }

    private async Task ExportAsync(Action export)
    {
        try
        {
            await Task.Run(export);
        }
        catch (Exception exception) when (TopLevel.GetTopLevel(this)?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.ShowCalculationError(exception);
        }
    }

}
