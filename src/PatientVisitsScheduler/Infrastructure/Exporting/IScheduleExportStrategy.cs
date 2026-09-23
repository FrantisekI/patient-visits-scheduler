using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure;

namespace PatientVisitsScheduler.Infrastructure.Exporting;

/// <summary>
/// Defines a pluggable strategy for rendering a schedule into a supported destination format.
/// </summary>
public interface IScheduleExportStrategy: IStrategyType
{
    /// <summary>
    /// In the file specified in path add section containing the scheduled result (e.g. table in sql or tab in excel)
    /// </summary>
    /// <param name="path">Path to the file you want to edit (need to match the extensions in SupportedEditExtensions)</param>
    /// <param name="schedule">The data you want to write to the output</param>
    /// <param name="options">Additional parameters you want to tell the strategy (e.g. sheet name)</param>
    void Edit(string path,  ScheduleResult schedule, ExportOptions options);
    
    /// <summary>
    /// Create new file containing the schedule result someone can read it
    /// </summary>
    /// <param name="path">Path to the file you want the schedule to store to (need to match the extension in DefaultCreateExtension)</param>
    /// <param name="schedule">The data you want to write to the output</param>
    /// <param name="options">Additional parameters you want to tell the strategy (e.g. sheet name)</param>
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
