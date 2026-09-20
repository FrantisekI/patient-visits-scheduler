using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.Infrastructure;

namespace PatientVisitsScheduler.Infrastructure.Exporting;

/// <summary>
/// Defines a pluggable strategy for rendering a schedule into an Excel worksheet.
/// </summary>
public interface IScheduleExportStrategy: IStrategyType
{
    /// <summary>
    /// Unique identifier for this strategy (e.g., "basic-dump", "calendar-grid").
    /// </summary>
    string Key { get; }

    /// <summary>
    /// Human-readable name or description for CLI/UI selection.
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Renders the visits onto the provided worksheet.
    /// </summary>
    void Export(IXLWorksheet worksheet, ScheduleResult schedule, ExportOptions options);
}
