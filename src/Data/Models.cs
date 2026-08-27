namespace PatientVisitsScheduler.Data;

/// <summary>
/// Intermediate data representation read from Excel or Database.
/// </summary>
// public record NurseRecord(
//     string Name,
//     int WeeklyAvailableMinutes,
//     bool[] AvailableDays // 7 days: [0]=Mon, [1]=Tue, ..., [6]=Sun
// );
//
// public record PatientRecord(
//     string Name,
//     int TotalRequiredMinutes,
//     int MinVisitsCount
// );

public readonly record struct NurseRequirements
{
    private static int _nextId = 0;
    
    public readonly String NurseName;
    public readonly Time WorkTimePerWeek;
    public readonly bool[] AvailableDays; // 7 days: [0]=Mon, [1]=Tue, ..., [6]=Sun
    
    public int Id { get; }

    public NurseRequirements(string nurseName, Time workTimePerWeek)
    {
        NurseName = nurseName;
        WorkTimePerWeek = workTimePerWeek;
        
        AvailableDays = Enumerable.Repeat(true, AppData.WorkDaysPerWeek).ToArray()
            .Concat(Enumerable.Repeat(false, AppData.DaysPerWeek - AppData.WorkDaysPerWeek)).ToArray();
        Id = _nextId++;
    }
    
    public NurseRequirements(string nurseName, Time workTimePerWeek, bool[]  availableDays)
    {
        NurseName = nurseName;
        WorkTimePerWeek = workTimePerWeek;
        AvailableDays = availableDays;
        Id = _nextId++;
    }
    
    public NurseRequirements(string nurseName, Time workTimePerWeek, bool[] availableDays,  int id)
    {
        NurseName = nurseName;
        WorkTimePerWeek = workTimePerWeek;
        AvailableDays = availableDays;
        Id = id;
        _nextId = Math.Max(Id + 1, _nextId);
    }
}

public readonly record struct PatientRequirements
{
    private static int _nextId = 0;
    
    public readonly String PatientName;
    public readonly Time MinVisitsTimePerWeek;
    public readonly int MinVisitsCount;
    public int Id { get;}

    public PatientRequirements(string patientName, Time minVisitsTimePerWeek, int minVisitsCount)
    {
        PatientName = patientName;
        MinVisitsTimePerWeek = minVisitsTimePerWeek;
        MinVisitsCount = minVisitsCount;
        Id =  _nextId++;        
    }
    public PatientRequirements(string patientName, Time minVisitsTimePerWeek, int minVisitsCount, int id)
    {
        PatientName = patientName;
        MinVisitsTimePerWeek = minVisitsTimePerWeek;
        MinVisitsCount = minVisitsCount;
        Id = id;
        _nextId = Math.Max(Id + 1, _nextId);
    }

    public Time GetRequiredVisitDuration()
    {
        return GetOneVisitDuration() * MinVisitsCount;
    }

    /**
     * TODO: currently we return every time the same duration, which doesn't satisfy the total required length.
     * We should later return for some shifts longer and for some shorter duration to make up the time in total.
     */
    public Time GetOneVisitDuration()
    {
        return MinVisitsTimePerWeek / MinVisitsCount;
    }
}
