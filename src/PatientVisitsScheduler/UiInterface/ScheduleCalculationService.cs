using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.Sat;
using System.Threading;

namespace PatientVisitsScheduler.UiInterface;
public enum ScheduleCalculationStage
{
    ReadingWorkbook,
    BuildingModel,
    Solving,
    ExportingResult
}

public record ScheduleCalculationProgress(
    ScheduleCalculationStage Stage,
    string Message);


public class ScheduleCalculationService
{
    public ScheduleResult Calculate(
        string workbookPath,
        IProgress<ScheduleCalculationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(new(
            ScheduleCalculationStage.ReadingWorkbook,
            "Reading workbook…"));

        var (nurses, patients) = ExcelReader.ReadFile(workbookPath);
        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(new(
            ScheduleCalculationStage.BuildingModel,
            "Preparing solver model…"));

        var satRunner = new SatRunner(nurses, patients);

        progress?.Report(new(
            ScheduleCalculationStage.Solving,
            "Solving schedule…"));

        return satRunner.Run(cancellationToken);
    }

}
