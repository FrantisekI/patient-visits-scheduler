namespace PatientVisitsScheduler.Data;

/// <summary>
/// Represents an assigned visit by a nurse to a patient.
/// </summary>
public record ScheduledVisit(
    int Day,
    NurseRequirements Nurse,
    PatientRequirements Patient,
    Time StartTime,
    Time Duration
)
{
    public Time EndTime => StartTime + Duration;
}

/// <summary>
/// A user-facing reason why a schedule could not be created.
/// Add these to <see cref="ScheduleResult.Issues"/> when the scheduler can identify
/// a conflicting requirement; the results screen displays every message automatically.
/// </summary>
public record ScheduleIssue(
    string Subject, 
    int Id,
    string Message);

/// <summary>
/// Result of the SAT scheduler, including any explanations of infeasibility.
/// </summary>
public record ScheduleResult(
    bool IsFeasible,
    List<ScheduledVisit> Visits,
    List<ScheduleIssue> Issues
);
