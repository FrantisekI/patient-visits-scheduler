using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Infrastructure.Solving;

public interface ISolverConstraintsStrategy : IStrategyType
{
    ScheduleResult Solve(ScheduleInput input, CancellationToken cancellationToken = default);
}