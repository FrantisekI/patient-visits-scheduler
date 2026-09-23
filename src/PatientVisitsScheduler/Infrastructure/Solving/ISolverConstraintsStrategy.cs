using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Solving;

public interface ISolverConstraintsStrategy : IStrategyType
{
    /// <summary>
    /// Solves with the supplied maximum execution time. A missing limit means two minutes.
    /// </summary>
    /// <param name="input">Representation of constraints we want to satisfy</param>
    /// <param name="cancellationToken">Object which can be used to cancel the execution of sat runner mid run</param>
    /// <param name="maximumExecutionTime">After this time elapses, the solving is stopped</param>
    /// <returns></returns>
    ScheduleResult Solve(
        ScheduleInput input,
        CancellationToken cancellationToken = default,
        TimeSpan? maximumExecutionTime = null);
}
