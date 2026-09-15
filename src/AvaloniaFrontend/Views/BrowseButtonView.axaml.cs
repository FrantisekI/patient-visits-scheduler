using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace AvaloniaFrontend;

public partial class BrowseButtonView : UserControl
{
    private async void BrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        Console.WriteLine("HELLO");
    }

    public BrowseButtonView()
    {
        InitializeComponent();
    }
}