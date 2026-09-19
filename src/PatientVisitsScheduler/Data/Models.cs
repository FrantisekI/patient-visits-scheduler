namespace PatientVisitsScheduler.Data;

/// <summary>
/// Strongly-typed identifier for a Nurse.
/// </summary>
public readonly record struct NurseId(int Value) : IComparable<NurseId>
{
    public static implicit operator int(NurseId id) => id.Value;
    public static implicit operator NurseId(int value) => new(value);

    public static NurseId operator ++(NurseId id) => new(id.Value + 1);
    public static NurseId operator +(NurseId id, int count) => new(id.Value + count);

    public static bool operator <(NurseId a, NurseId b) => a.Value < b.Value;
    public static bool operator >(NurseId a, NurseId b) => a.Value > b.Value;
    public static bool operator <=(NurseId a, NurseId b) => a.Value <= b.Value;
    public static bool operator >=(NurseId a, NurseId b) => a.Value >= b.Value;

    public int CompareTo(NurseId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString();
}

/// <summary>
/// Strongly-typed identifier for a Patient.
/// </summary>
public readonly record struct PatientId(int Value) : IComparable<PatientId>
{
    public static implicit operator int(PatientId id) => id.Value;
    public static implicit operator PatientId(int value) => new(value);

    public static PatientId operator ++(PatientId id) => new(id.Value + 1);
    public static PatientId operator +(PatientId id, int count) => new(id.Value + count);

    public static bool operator <(PatientId a, PatientId b) => a.Value < b.Value;
    public static bool operator >(PatientId a, PatientId b) => a.Value > b.Value;
    public static bool operator <=(PatientId a, PatientId b) => a.Value <= b.Value;
    public static bool operator >=(PatientId a, PatientId b) => a.Value >= b.Value;

    public int CompareTo(PatientId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString();
}

/// <summary>
/// Nurse scheduling requirements and weekly availability.
/// </summary>
public readonly record struct NurseRequirements
{
    private static int _nextId = 0;

    public NurseId Id { get; }
    public string NurseName { get; }
    public Time WorkTimePerWeek { get; }
    public bool[] AvailableDays { get; } // 7 days: [0]=Mon, [1]=Tue, ..., [6]=Sun

    public NurseRequirements(string nurseName, Time workTimePerWeek)
        : this(nurseName, workTimePerWeek, CreateDefaultAvailableDays())
    {
    }

    public NurseRequirements(string nurseName, Time workTimePerWeek, bool[] availableDays)
        : this(nurseName, workTimePerWeek, availableDays, new NurseId(Interlocked.Increment(ref _nextId) - 1))
    {
    }

    public NurseRequirements(string nurseName, Time workTimePerWeek, bool[] availableDays, NurseId id)
    {
        Id = id;
        NurseName = nurseName;
        WorkTimePerWeek = workTimePerWeek;
        AvailableDays = availableDays;

        // Ensure next generated ID stays above any explicitly provided ID
        int currentNext;
        do
        {
            currentNext = Volatile.Read(ref _nextId);
            if (id.Value + 1 <= currentNext) break;
        } while (Interlocked.CompareExchange(ref _nextId, id.Value + 1, currentNext) != currentNext);
    }

    private static bool[] CreateDefaultAvailableDays()
    {
        var days = new bool[AppData.DaysPerWeek];
        for (int i = 0; i < AppData.WorkDaysPerWeek; i++)
        {
            days[i] = true;
        }
        return days;
    }
}

/// <summary>
/// Patient care requirements for scheduling visits.
/// </summary>
public readonly record struct PatientRequirements
{
    private static int _nextId = 0;

    public PatientId Id { get; }
    public string PatientName { get; }
    public Time MinVisitsTimePerWeek { get; }
    public int MinVisitsCount { get; }

    public PatientRequirements(string patientName, Time minVisitsTimePerWeek, int minVisitsCount)
        : this(patientName, minVisitsTimePerWeek, minVisitsCount, new PatientId(Interlocked.Increment(ref _nextId) - 1))
    {
    }

    public PatientRequirements(string patientName, Time minVisitsTimePerWeek, int minVisitsCount, PatientId id)
    {
        Id = id;
        PatientName = patientName;
        MinVisitsTimePerWeek = minVisitsTimePerWeek;
        MinVisitsCount = minVisitsCount;

        // Ensure next generated ID stays above any explicitly provided ID
        int currentNext;
        do
        {
            currentNext = Volatile.Read(ref _nextId);
            if (id.Value + 1 <= currentNext) break;
        } while (Interlocked.CompareExchange(ref _nextId, id.Value + 1, currentNext) != currentNext);
    }

    public Time GetRequiredVisitDuration() => GetOneVisitDuration() * MinVisitsCount;

    /**
     * TODO: currently we return every time the same duration, which doesn't satisfy the total required length.
     * We should later return for some shifts longer and for some shorter duration to make up the time in total.
     */
    public Time GetOneVisitDuration() => MinVisitsTimePerWeek / MinVisitsCount;
}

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
public record ScheduleIssue(string Message);

/// <summary>
/// Result of the SAT scheduler, including any explanations of infeasibility.
/// </summary>
public record ScheduleResult(
    bool IsFeasible,
    List<ScheduledVisit> Visits,
    List<ScheduleIssue> Issues
);
