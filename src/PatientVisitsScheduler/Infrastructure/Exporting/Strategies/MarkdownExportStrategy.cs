using System.Text;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Exporting.Strategies;

/// <summary>
/// Creates a compact, human-readable Markdown summary of a generated schedule.
/// </summary>
public sealed class MarkdownExportStrategy : IScheduleExportStrategy
{
    public string Key => "markdown";
    public string DisplayName => "Markdown schedule summary";
    public string[] SupportedEditExtensions => [];
    public string? DefaultCreateExtension => ".md";

    public void Edit(string path, ScheduleResult schedule, ExportOptions options) =>
        throw new NotSupportedException("Markdown exports are created as new files and cannot edit an existing file.");

    public void CreateNew(string path, ScheduleResult schedule, ExportOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(options);

        File.WriteAllText(path, Render(schedule, options));
    }

    private static string Render(ScheduleResult schedule, ExportOptions options)
    {
        var visits = schedule.Visits
            .OrderBy(visit => visit.Nurse.NurseName)
            .ThenBy(visit => visit.Day)
            .ThenBy(visit => visit.StartTime)
            .ToList();

        var markdown = new StringBuilder();
        markdown.AppendLine("# Schedule overview");
        markdown.AppendLine();
        markdown.AppendLine("This is a quick, human-readable view of the generated schedule.");
        markdown.AppendLine($"- **Week starts (Monday):** {options.WeekStartDate:yyyy-MM-dd}");
        markdown.AppendLine($"- **Scheduled visits:** {visits.Count}");
        markdown.AppendLine($"- **Schedule status:** {(schedule.IsFeasible ? "Feasible" : "Not feasible")}");
        markdown.AppendLine();
        markdown.AppendLine("| Nurse Name | Workday Index (0-4) | Date | Start Time | End Time | Patient Name |");
        markdown.AppendLine("| --- | ---: | --- | --- | --- | --- |");

        foreach (var visit in visits)
        {
            var date = options.WeekStartDate.AddDays(visit.Day);
            markdown.Append("| ")
                .Append(EscapeCell(visit.Nurse.NurseName)).Append(" | ")
                .Append(visit.Day).Append(" | ")
                .Append(date.ToString("yyyy-MM-dd (ddd)")).Append(" | ")
                .Append(visit.StartTime).Append(" | ")
                .Append(visit.EndTime).Append(" | ")
                .Append(EscapeCell(visit.Patient.PatientName)).AppendLine(" |");
        }

        return markdown.ToString();
    }

    private static string EscapeCell(string value) =>
        value.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
}
