using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.ViewModels.Pages;
using PatientVisitsScheduler.Excel;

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
            TopLevel.GetTopLevel(this)?.StorageProvider is not { } storageProvider)
        {
            return;
        }

        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = viewModel.L["DownloadSchedule"],
            SuggestedFileName = "schedule.xlsx",
            FileTypeChoices =
            [
                new FilePickerFileType(viewModel.L["ExcelWorkbooks"])
                {
                    Patterns = ["*.xlsx"]
                }
            ]
        });

        if (file is null)
        {
            return;
        }

        await ExportAsync(
            () => new ExcelManager(file.Path.LocalPath).CreateWorkbookWithSchedule(viewModel.Result));
    }

    private async void SaveToExistingWorkbookButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not ResultsViewModel viewModel)
        {
            return;
        }

        await ExportAsync(
            () => new ExcelManager(viewModel.SourceWorkbookPath).ExportScheduleToNewWorksheet(viewModel.Result));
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
