using System;
using Avalonia.Controls;
using Avalonia.Threading;
using AvaloniaFrontend.ViewModels;

namespace AvaloniaFrontend.Views.Pages;

public partial class SolverRunningView : UserControl
{
    private readonly DispatcherTimer _spinnerTimer;
    private double _spinnerDashOffset;

    public SolverRunningView()
    {
        InitializeComponent();
        _spinnerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _spinnerTimer.Tick += SpinnerTimer_OnTick;
        AttachedToVisualTree += (_, _) => _spinnerTimer.Start();
        DetachedFromVisualTree += (_, _) => _spinnerTimer.Stop();
    }

    private void SpinnerTimer_OnTick(object? sender, EventArgs e)
    {
        _spinnerDashOffset = (_spinnerDashOffset + 0.45) % 20;
        Spinner.StrokeDashOffset = -_spinnerDashOffset;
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
