namespace PatientVisitsScheduler.Excel;

/// <summary>
/// Options passed to an Excel export strategy.
/// </summary>
public record ExportOptions(
    DateOnly WeekStartDate,
    string SheetName = "Schedule"
);
