using PatientVisitsScheduler.Database;
using PatientVisitsScheduler.Database.Strategies;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.Excel.Strategies;

namespace PatientVisitsScheduler.Infrastructure.Exporting;

public class ExportStrategyRegistry: StrategyRegistry<IScheduleExportStrategy>
{
    public ExportStrategyRegistry()
    {
        Register(new BasicDumpExportStrategy());
        Register(new SqliteScheduleWriter());
    }
}
