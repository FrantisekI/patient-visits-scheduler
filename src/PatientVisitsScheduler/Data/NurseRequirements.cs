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
/// Nurse scheduling requirements and weekly availability.
/// </summary>
public readonly record struct NurseRequirements
{
    private static int _nextId = 0;

    public NurseId Id { get; }
    public string NurseName { get; }
    public Time WorkTimePerWeek { get; }
    public bool[] AvailableDays { get; } // Workdays: [0]=Mon, [1]=Tue, ..., [4]=Fri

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
        ArgumentNullException.ThrowIfNull(availableDays);
        if (availableDays.Length != AppData.WorkDaysPerWeek)
        {
            throw new ArgumentException(
                $"Availability must provide exactly {AppData.WorkDaysPerWeek} workday values.",
                nameof(availableDays));
        }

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

    /// <summary>
    /// Usually all nurses work all workdays, but this can be overridden.
    /// </summary>
    /// <returns></returns>
    private static bool[] CreateDefaultAvailableDays()
    {
        var days = new bool[AppData.WorkDaysPerWeek];
        for (int i = 0; i < AppData.WorkDaysPerWeek; i++)
        {
            days[i] = true;
        }
        return days;
    }
}
