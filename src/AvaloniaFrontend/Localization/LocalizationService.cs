using System.Globalization;
using AvaloniaFrontend.Lang;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaFrontend.Localization;

public class LocalizationService : ObservableObject
{
    public string this[string key] =>
        Resources.ResourceManager.GetString(key, Resources.Culture)
        ?? $"[{key}]";
    
    public void SwitchLanguage(string cultureCode)
    {
        var culture = CultureInfo.GetCultureInfo(cultureCode);

        Resources.Culture = culture;

        // Also affects dates, times, and number formatting.
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Tells every binding that reads this service to refresh.
        OnPropertyChanged(string.Empty);
    }
}
