namespace PatientVisitsScheduler.Data;

public sealed class ScheduleInput
{
    public required List<NurseRequirements> Nurses { get; init; }
    public required List<PatientRequirements> Patients { get; init; }
}
