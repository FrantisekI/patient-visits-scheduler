using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaFrontend.Localization;
using AvaloniaFrontend.ViewModels;
using AvaloniaFrontend.Views;

namespace AvaloniaFrontend;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var localizer = new LocalizationService();
            localizer.SwitchLanguage("cs");

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(localizer),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
