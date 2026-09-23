using System.Net;
using System.Text;
using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Exporting.Strategies;

/// <summary>Creates an HTML nurse-by-nurse timeline using merged table cells.</summary>
public sealed class HtmlNurseTimelineExportStrategy : IScheduleExportStrategy
{
    private static readonly int FirstSlot = AppData.MinWorkDayStart.ToSlot();
    private static readonly int LastSlot = AppData.MaxWorkDayEnd.ToSlot();

    public string Key => "html-nurse-timeline";
    public string DisplayName => "HTML nurse timeline";
    public string[] SupportedEditExtensions => [];
    public string? DefaultCreateExtension => ".html";

    public void Edit(string path, ScheduleResult schedule, ExportOptions options) =>
        throw new NotSupportedException("HTML timelines are created as new files and cannot edit an existing file.");

    public void CreateNew(string path, ScheduleResult schedule, ExportOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(options);
        File.WriteAllText(path, Render(schedule, options));
    }

    private static string Render(ScheduleResult schedule, ExportOptions options)
    {
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Schedule timeline</title>");
        html.AppendLine("<style>body{font-family:system-ui,sans-serif;margin:2rem;color:#1f2937}table{border-collapse:collapse;margin:1rem 0 2rem;min-width:100%}th,td{border:1px solid #cbd5e1;padding:.45rem;text-align:center}th{background:#e2e8f0}th.day{white-space:nowrap}td.visit{background:#bfdbfe;font-weight:600}td.empty{background:#f8fafc}p.meta{color:#475569}</style></head><body>");
        html.AppendLine("<h1>Schedule overview</h1>");
        html.AppendLine("<p>This compact timeline shows when every nurse is scheduled and which patient each visit serves.</p>");
        html.AppendLine($"<p class=\"meta\"><strong>Week starts (Monday):</strong> {options.WeekStartDate:yyyy-MM-dd}<br><strong>Scheduled visits:</strong> {schedule.Visits.Count}<br><strong>Schedule status:</strong> {(schedule.IsFeasible ? "Feasible" : "Not feasible")}</p>");

        foreach (var nurseVisits in schedule.Visits.GroupBy(visit => visit.Nurse).OrderBy(group => group.Key.NurseName))
        {
            html.AppendLine($"<h2>{Encode(nurseVisits.Key.NurseName)}</h2>");
            html.AppendLine("<table><thead><tr><th rowspan=\"2\">Day</th>");
            for (var slot = FirstSlot; slot < LastSlot; slot += 2)
            {
                html.AppendLine($"<th colspan=\"2\">{Time.FromSlot(slot)}</th>");
            }

            html.AppendLine("</tr><tr>");
            for (var slot = FirstSlot; slot < LastSlot; slot++)
            {
                html.AppendLine($"<th>{Time.FromSlot(slot)}</th>");
            }

            html.AppendLine("</tr></thead><tbody>");
            for (var day = 0; day < AppData.WorkDaysPerWeek; day++)
            {
                html.AppendLine($"<tr><th class=\"day\">{options.WeekStartDate.AddDays(day):ddd}<br>{options.WeekStartDate.AddDays(day):yyyy-MM-dd}</th>");
                AppendDay(html, nurseVisits.Where(visit => visit.Day == day));
                html.AppendLine("</tr>");
            }

            html.AppendLine("</tbody></table>");
        }

        if (schedule.Visits.Count == 0)
        {
            html.AppendLine("<p>No visits were scheduled.</p>");
        }

        html.AppendLine("</body></html>");
        return html.ToString();
    }

    private static void AppendDay(StringBuilder html, IEnumerable<ScheduledVisit> visits)
    {
        var cursor = FirstSlot;
        foreach (var visit in visits.OrderBy(visit => visit.StartTime))
        {
            var start = visit.StartTime.ToSlot();
            var end = visit.EndTime.ToSlot();
            AppendEmptyCells(html, start - cursor);
            html.AppendLine($"<td class=\"visit\" colspan=\"{end - start}\">{Encode(visit.Patient.PatientName)}<br><small>{visit.StartTime}–{visit.EndTime}</small></td>");
            cursor = end;
        }

        AppendEmptyCells(html, LastSlot - cursor);
    }

    private static void AppendEmptyCells(StringBuilder html, int count)
    {
        if (count > 0)
        {
            html.AppendLine($"<td class=\"empty\" colspan=\"{count}\"></td>");
        }
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
