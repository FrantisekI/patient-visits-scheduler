using System;
using Avalonia.Controls;
using Avalonia.Threading;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.ViewModels.Pages;

namespace AvaloniaFrontend.Views.Pages;

public partial class SolverRunningView : UserControl
{
    private readonly DispatcherTimer _progressTimer;

    public SolverRunningView()
    {
        InitializeComponent();
        _progressTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _progressTimer.Tick += ProgressTimer_OnTick;
        AttachedToVisualTree += (_, _) =>
        {
            UpdateProgress();
            _progressTimer.Start();
        };
        DetachedFromVisualTree += (_, _) => _progressTimer.Stop();
    }

    private void ProgressTimer_OnTick(object? sender, EventArgs e)
    {
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        if (DataContext is SolverRunningViewModel viewModel)
        {
            viewModel.UpdateProgress();
        }
    }

    private void CancelButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.DataContext is MainViewModel mainViewModel)
        {
            mainViewModel.CancelCalculation();
            mainViewModel.ShowUpload();
        }
    }
}
