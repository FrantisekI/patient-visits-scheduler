namespace PatientVisitsScheduler.Data;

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
        if (minVisitsCount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minVisitsCount),
                "Minimum visit count must be positive.");
        }

        if (minVisitsTimePerWeek.ToSlot() < minVisitsCount)
        {
            throw new ArgumentException(
                "Weekly required time must provide at least one time slot for every minimum visit.",
                nameof(minVisitsTimePerWeek));
        }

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

    /// <summary>
    /// Gets the total care time required across all visits in the week.
    /// </summary>
    public Time GetRequiredVisitDuration() => MinVisitsTimePerWeek;

    /**
     * This is the shortest permitted visit. When the weekly time is not divisible
     * by the visit count, the solver gives the remaining visits one additional
     * time slot so that all visit durations sum to the weekly requirement.
     */
    public Time GetOneVisitDuration() => MinVisitsTimePerWeek / MinVisitsCount;
}
