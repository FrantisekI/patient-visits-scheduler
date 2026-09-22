using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Database;

namespace PatientVisitsScheduler.Tests;

public sealed class SqliteManagerTests : IDisposable
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.sqlite");

    [Fact]
    public void ReadInput_ReturnsRequirementsStoredInSqlite()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(240), [true, false, true, false, false, false, false])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 2)]);

        var (nurses, patients) = manager.ReadInput();

        var nurse = Assert.Single(nurses);
        Assert.Equal("Ada", nurse.NurseName);
        Assert.Equal(240, nurse.WorkTimePerWeek.TotalMinutes);
        Assert.Equal(AppData.WorkDaysPerWeek, nurse.AvailableDays.Length);
        Assert.True(nurse.AvailableDays[0]);
        Assert.True(nurse.AvailableDays[2]);
        Assert.Equal("Ben", Assert.Single(patients).PatientName);
    }

    [Fact]
    public void ExportSchedule_ReplacesPreviouslyExportedVisits()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(240), [true, true, true, true, true, false, false])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);

        var (nurses, patients) = manager.ReadInput();
        var visit = new ScheduledVisit(0, nurses[0], patients[0], Time.FromMinutes(30), Time.FromMinutes(60));

        manager.ExportSchedule(new ScheduleResult(true, [visit], []));
        manager.ExportSchedule(new ScheduleResult(true, [], []));

        Assert.Empty(manager.ReadSchedule());
    }

    public void Dispose()
    {
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
