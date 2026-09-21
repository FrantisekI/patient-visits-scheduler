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
    void Edit(string path,  ScheduleResult schedule, ExportOptions options);
    void CreateNew(string path, ScheduleResult schedule, ExportOptions options);
    
    /// <summary>
    /// Include dots
    /// 
    /// All the extensions that we can edit or export to.
    /// If it is not possible to edit a file, than keep this empty and only add the extension to DefaultCreateExtension
    /// </summary>
    string[] SupportedEditExtensions { get; }
    /// <summary>
    /// Include dots
    /// 
    /// When clicked on download new file, this is the default extension which we will use.
    /// If it is forbidden to create the file (only editing possible) make this null
    /// </summary>
    string? DefaultCreateExtension { get; }
}
