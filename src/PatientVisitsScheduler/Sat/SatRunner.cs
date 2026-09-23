using Google.OrTools.Sat;
using PatientVisitsScheduler.Data;
using System.Threading;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.Solving;
using static PatientVisitsScheduler.AppData;

namespace PatientVisitsScheduler.Sat;

public class SatRunner
{
    public SolverStrategyRegistry SolverRegistry { get; }
    public SatRunner(SolverStrategyRegistry? solverRegistry = null)
    {
        SolverRegistry = solverRegistry ?? new SolverStrategyRegistry();
    }

    /// <summary>
    /// Calculates a schedule and stops the CP-SAT search if cancellation is requested.
    /// </summary>
    /// <param name="input">Constraints the solver should satisfy.</param>
    /// <param name="cancellationToken">A token that can stop an in-progress search.</param>
    /// <param name="strategyKey">Unique identifier of strategy.</param>
    public ScheduleResult Run(
        ScheduleInput input,
        CancellationToken cancellationToken = default,
        string strategyKey = "basic-nurse-patient-solver",
        TimeSpan? maximumExecutionTime = null)
    {
        var solverConstraintsStrategy = SolverRegistry.GetStrategy(strategyKey);
        return solverConstraintsStrategy.Solve(
            input,
            cancellationToken,
            maximumExecutionTime ?? TimeSpan.FromMinutes(2));
    }
}
