using PatientVisitsScheduler.Database;
using PatientVisitsScheduler.Database.Strategies;
using PatientVisitsScheduler.Excel.Strategies;
using PatientVisitsScheduler.Infrastructure.Exporting.Strategies;

namespace PatientVisitsScheduler.Infrastructure.Exporting;

public class ExportStrategyRegistry: StrategyRegistry<IScheduleExportStrategy>
{
    public ExportStrategyRegistry()
    {
        Register(new BasicDumpExportStrategy());
        Register(new MarkdownExportStrategy());
        Register(new HtmlNurseTimelineExportStrategy());
        Register(new ExcelNurseTimelineExportStrategy());
        Register(new SqliteScheduleWriter());
    }
}
