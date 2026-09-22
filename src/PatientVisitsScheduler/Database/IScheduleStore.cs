using PatientVisitsScheduler.Data;

namespace PatientVisitsScheduler.Database;

/// <summary>
/// Persistence boundary used by SQLite input/output strategies.
/// It deliberately exposes only operations needed by scheduling, not SQL details.
/// </summary>
internal interface IScheduleStore
{
    ScheduleInput ReadInput();
    void ReplaceSchedule(ScheduleResult schedule);
}
