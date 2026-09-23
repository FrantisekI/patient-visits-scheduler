using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Solving;

public interface ISolverConstraintsStrategy : IStrategyType
{
    /// <summary>Solves with the supplied maximum execution time. A missing limit means two minutes.</summary>
    ScheduleResult Solve(
        ScheduleInput input,
        CancellationToken cancellationToken = default,
        TimeSpan? maximumExecutionTime = null);
}
