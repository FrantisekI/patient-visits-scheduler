using System;

namespace AvaloniaFrontend.ViewModels;

/// <summary>A user-selectable upper bound for a CP-SAT solve.</summary>
public sealed record SolverTimeLimitOption(TimeSpan Duration, string DisplayName);
