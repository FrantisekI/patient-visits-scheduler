using System.Collections.Generic;

namespace AvaloniaFrontend.ViewModels;

/// <summary>
/// A strategy that can be selected from the in-app settings panel.
/// </summary>
public sealed record StrategyOption(
    string Key,
    string DisplayName,
    IReadOnlyList<string> SupportedExtensions);
