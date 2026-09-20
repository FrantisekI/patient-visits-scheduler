namespace PatientVisitsScheduler.Data;

public sealed class ScheduleInput
{
    public required IReadOnlyList<NurseRequirements> Nurses { get; init; }
    public required IReadOnlyList<PatientRequirements> Patients { get; init; }
}
