using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Sat;
using System.Threading;
using PatientVisitsScheduler.Infrastructure.FileReading;
using PatientVisitsScheduler.Infrastructure.Solving;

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
    public LoaderStrategyRegistry LoaderRegistry { get; }
    public SolverStrategyRegistry SolverRegistry { get; }

    public ScheduleCalculationService(
        LoaderStrategyRegistry? loaderRegistry = null,
        SolverStrategyRegistry? solverRegistry = null)
    {
        LoaderRegistry = loaderRegistry ?? new LoaderStrategyRegistry();
        SolverRegistry = solverRegistry ?? new SolverStrategyRegistry();
    }

    public ScheduleResult Calculate(
        string workbookPath,
        IProgress<ScheduleCalculationProgress>? progress = null,
        CancellationToken cancellationToken = default,
        string readerStrategyKey = "basic-read",
        string solverStrategyKey = "basic-nurse-patient-solver",
        TimeSpan? maximumSolverTime = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(new(
            ScheduleCalculationStage.ReadingWorkbook,
            "Reading workbook…"));

        var scheduleInput = LoaderRegistry.GetStrategy(readerStrategyKey).Read(workbookPath);
        cancellationToken.ThrowIfCancellationRequested();

        progress?.Report(new(
            ScheduleCalculationStage.BuildingModel,
            "Preparing solver model…"));

        var satRunner = new SatRunner(SolverRegistry);

        progress?.Report(new(
            ScheduleCalculationStage.Solving,
            "Solving schedule…"));

        return satRunner.Run(scheduleInput, cancellationToken, solverStrategyKey, maximumSolverTime);
    }

}
