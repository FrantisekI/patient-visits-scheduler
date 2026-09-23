using Microsoft.Data.Sqlite;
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
            [new NurseRequirements("Ada", Time.FromMinutes(240), [true, false, true, false, false])],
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
    public void ReadInput_RoundTripsMultipleRequirementsAndAvailability()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [
                new NurseRequirements("Ada", Time.FromMinutes(210), [true, false, true, false, true]),
                new NurseRequirements("Bea", Time.FromMinutes(480), [false, false, false, false, false])
            ],
            [
                new PatientRequirements("Chris", Time.FromMinutes(90), 3),
                new PatientRequirements("Drew", Time.FromMinutes(120), 2)
            ]);

        var (nurses, patients) = manager.ReadInput();

        Assert.Collection(nurses,
            nurse =>
            {
                Assert.Equal("Ada", nurse.NurseName);
                Assert.Equal(210, nurse.WorkTimePerWeek.TotalMinutes);
                Assert.Equal([true, false, true, false, true], nurse.AvailableDays);
            },
            nurse =>
            {
                Assert.Equal("Bea", nurse.NurseName);
                Assert.Equal(480, nurse.WorkTimePerWeek.TotalMinutes);
                Assert.Equal([false, false, false, false, false], nurse.AvailableDays);
            });
        Assert.Collection(patients,
            patient =>
            {
                Assert.Equal("Chris", patient.PatientName);
                Assert.Equal(90, patient.MinVisitsTimePerWeek.TotalMinutes);
                Assert.Equal(3, patient.MinVisitsCount);
            },
            patient =>
            {
                Assert.Equal("Drew", patient.PatientName);
                Assert.Equal(120, patient.MinVisitsTimePerWeek.TotalMinutes);
                Assert.Equal(2, patient.MinVisitsCount);
            });
    }

    [Fact]
    public void SaveInput_RoundTripsExplicitRequirementIds()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, false, true, false, false], 42)],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1, 99)]);

        var (nurses, patients) = manager.ReadInput();

        Assert.Equal(42, Assert.Single(nurses).Id.Value);
        Assert.Equal(99, Assert.Single(patients).Id.Value);
    }

    [Fact]
    public void SaveInput_ASecondImport_ReplacesThePreviousRequirements()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("First nurse", Time.FromMinutes(240), [true, true, true, true, true])],
            [new PatientRequirements("First patient", Time.FromMinutes(60), 1)]);

        manager.SaveInput(
            [new NurseRequirements("Replacement nurse", Time.FromMinutes(480), [false, true, false, true, false])],
            [new PatientRequirements("Replacement patient", Time.FromMinutes(120), 2)]);

        var (nurses, patients) = manager.ReadInput();

        var nurse = Assert.Single(nurses);
        Assert.Equal("Replacement nurse", nurse.NurseName);
        Assert.Equal([false, true, false, true, false], nurse.AvailableDays);
        var patient = Assert.Single(patients);
        Assert.Equal("Replacement patient", patient.PatientName);
        Assert.Equal(120, patient.MinVisitsTimePerWeek.TotalMinutes);
        Assert.Equal(2, patient.MinVisitsCount);
    }

    [Fact]
    public void SaveInput_WithInvalidNurseCapacity_RejectsTheImportAndKeepsExistingRequirements()
    {
        var manager = CreateManagerWithOneRequirementSet();

        Assert.Throws<ArgumentException>(() => manager.SaveInput(
            [new NurseRequirements("Invalid", Time.FromMinutes(0), [true, true, true, true, true])],
            [new PatientRequirements("Replacement", Time.FromMinutes(60), 1)]));

        AssertExistingRequirementSet(manager);
    }

    [Fact]
    public void SaveInput_WithDuplicateNurseId_RejectsTheImportAndKeepsExistingRequirements()
    {
        var manager = CreateManagerWithOneRequirementSet();
        var sharedId = new NurseId(9000);

        Assert.Throws<ArgumentException>(() => manager.SaveInput(
            [
                new NurseRequirements("First", Time.FromMinutes(60), [true, true, true, true, true], sharedId),
                new NurseRequirements("Second", Time.FromMinutes(60), [true, true, true, true, true], sharedId)
            ],
            [new PatientRequirements("Replacement", Time.FromMinutes(60), 1)]));

        AssertExistingRequirementSet(manager);
    }

    [Fact]
    public void ExportSchedule_ReplacesPreviouslyExportedVisits()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(240), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);

        var (nurses, patients) = manager.ReadInput();
        var visit = new ScheduledVisit(0, nurses[0], patients[0], Time.FromMinutes(420), Time.FromMinutes(60));

        manager.ExportSchedule(new ScheduleResult(true, [visit], []));
        manager.ExportSchedule(new ScheduleResult(true, [], []));

        Assert.Empty(manager.ReadSchedule());
    }

    [Fact]
    public void ExportSchedule_RoundTripsVisitDetailsAndReplacesStaleVisits()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [
                new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true]),
                new NurseRequirements("Bea", Time.FromMinutes(480), [true, true, true, true, true])
            ],
            [
                new PatientRequirements("Chris", Time.FromMinutes(60), 1),
                new PatientRequirements("Drew", Time.FromMinutes(90), 1)
            ]);
        var (nurses, patients) = manager.ReadInput();
        var firstVisit = new ScheduledVisit(2, nurses[1], patients[1], Time.FromMinutes(600), Time.FromMinutes(90));
        var secondVisit = new ScheduledVisit(0, nurses[0], patients[0], Time.FromMinutes(480), Time.FromMinutes(60));

        manager.ExportSchedule(new ScheduleResult(true, [firstVisit, secondVisit], []));

        var exportedVisits = manager.ReadSchedule();

        Assert.Collection(exportedVisits,
            visit => AssertVisit(visit, 0, "Ada", "Chris", 480, 60),
            visit => AssertVisit(visit, 2, "Bea", "Drew", 600, 90));

        manager.ExportSchedule(new ScheduleResult(true, [firstVisit], []));

        var replacementVisits = manager.ReadSchedule();
        Assert.Single(replacementVisits);
        AssertVisit(replacementVisits[0], 2, "Bea", "Drew", 600, 90);
    }

    [Fact]
    public void ExportSchedule_WhenAVisitReferencesAnUnknownNurse_RollsBackAndKeepsThePreviousSchedule()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = manager.ReadInput();
        var existingVisit = new ScheduledVisit(
            0, nurses[0], patients[0], Time.FromMinutes(420), Time.FromMinutes(60));
        manager.ExportSchedule(new ScheduleResult(true, [existingVisit], []));

        var unknownNurse = new NurseRequirements(
            "Not stored", Time.FromMinutes(480), [true, true, true, true, true],
            new NurseId(nurses[0].Id.Value + 100_000));
        var invalidVisit = new ScheduledVisit(
            1, unknownNurse, patients[0], Time.FromMinutes(480), Time.FromMinutes(60));

        Assert.Throws<SqliteException>(() =>
            manager.ExportSchedule(new ScheduleResult(true, [invalidVisit], [])));

        var remainingVisit = Assert.Single(manager.ReadSchedule());
        AssertVisit(remainingVisit, 0, "Ada", "Ben", 420, 60);
    }

    [Fact]
    public void ReadSchedule_WhenStoredVisitReferencesMissingNurse_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (_, patients) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                PRAGMA foreign_keys = OFF;
                INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
                VALUES (0, 999999, $patientId, 420, 60);";
            command.Parameters.AddWithValue("$patientId", patients[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadSchedule());

        Assert.Contains("missing nurse", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadSchedule_WhenStoredVisitReferencesMissingPatient_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, _) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                PRAGMA foreign_keys = OFF;
                INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
                VALUES (0, $nurseId, 999999, 420, 60);";
            command.Parameters.AddWithValue("$nurseId", nurses[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadSchedule());

        Assert.Contains("missing patient", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadSchedule_WhenStoredVisitHasInvalidWorkday_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
                VALUES (5, $nurseId, $patientId, 420, 60);";
            command.Parameters.AddWithValue("$nurseId", nurses[0].Id.Value);
            command.Parameters.AddWithValue("$patientId", patients[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadSchedule());

        Assert.Contains("day", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadSchedule_WhenStoredVisitHasNoDuration_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
                VALUES (0, $nurseId, $patientId, 420, 0);";
            command.Parameters.AddWithValue("$nurseId", nurses[0].Id.Value);
            command.Parameters.AddWithValue("$patientId", patients[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadSchedule());

        Assert.Contains("duration", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadSchedule_WhenStoredVisitEndsAfterTheWorkday_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
                VALUES (0, $nurseId, $patientId, 1050, 60);";
            command.Parameters.AddWithValue("$nurseId", nurses[0].Id.Value);
            command.Parameters.AddWithValue("$patientId", patients[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadSchedule());

        Assert.Contains("workday", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadSchedule_WhenStoredVisitTimeIsNotQuantileAligned_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO scheduled_visits (day, nurse_id, patient_id, start_minutes, duration_minutes)
                VALUES (0, $nurseId, $patientId, 421, 60);";
            command.Parameters.AddWithValue("$nurseId", nurses[0].Id.Value);
            command.Parameters.AddWithValue("$patientId", patients[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadSchedule());

        Assert.Contains("quantile", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadInput_WhenStoredAvailabilityHasInvalidWorkday_ReportsCorruptDatabase()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, _) = manager.ReadInput();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO nurse_availabilities (nurse_id, day_of_week)
                VALUES ($nurseId, 5);";
            command.Parameters.AddWithValue("$nurseId", nurses[0].Id.Value);
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadInput());

        Assert.Contains("availability", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UPDATE nurses SET name = '';", "nurse name")]
    [InlineData("UPDATE nurses SET weekly_available_minutes = 0;", "weekly available")]
    [InlineData("UPDATE nurses SET id = -1;", "nurse ID")]
    [InlineData("UPDATE patients SET name = '';", "patient name")]
    [InlineData("UPDATE patients SET total_required_minutes = 0;", "total required")]
    [InlineData("UPDATE patients SET min_visits_count = 0;", "minimum visits")]
    [InlineData("UPDATE patients SET id = -1;", "patient ID")]
    public void ReadInput_WhenStoredRequirementValuesAreInvalid_ReportsCorruptDatabase(
        string corruptionSql,
        string expectedField)
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA foreign_keys = OFF; {corruptionSql}";
            command.ExecuteNonQuery();
        }

        var exception = Assert.Throws<InvalidDataException>(() => manager.ReadInput());

        Assert.Contains(expectedField, exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExportSchedule_WithInvalidVisitValues_RejectsTheReplacementAndKeepsTheOldSchedule()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = manager.ReadInput();
        var existingVisit = new ScheduledVisit(
            0, nurses[0], patients[0], Time.FromMinutes(420), Time.FromMinutes(60));
        manager.ExportSchedule(new ScheduleResult(true, [existingVisit], []));

        var invalidVisits = new[]
        {
            new ScheduledVisit(5, nurses[0], patients[0], Time.FromMinutes(420), Time.FromMinutes(60)),
            new ScheduledVisit(0, nurses[0], patients[0], Time.FromMinutes(420), Time.FromMinutes(0)),
            new ScheduledVisit(0, nurses[0], patients[0], Time.FromMinutes(1050), Time.FromMinutes(60))
        };

        foreach (var invalidVisit in invalidVisits)
        {
            var exception = Assert.Throws<ArgumentException>(() =>
                manager.ExportSchedule(new ScheduleResult(true, [invalidVisit], [])));
            Assert.Contains("Invalid scheduled visit", exception.Message);

            var remainingVisit = Assert.Single(manager.ReadSchedule());
            AssertVisit(remainingVisit, 0, "Ada", "Ben", 420, 60);
        }
    }

    private static void AssertVisit(
        ScheduledVisit visit,
        int expectedDay,
        string expectedNurse,
        string expectedPatient,
        int expectedStartMinutes,
        int expectedDurationMinutes)
    {
        Assert.Equal(expectedDay, visit.Day);
        Assert.Equal(expectedNurse, visit.Nurse.NurseName);
        Assert.Equal(expectedPatient, visit.Patient.PatientName);
        Assert.Equal(expectedStartMinutes, visit.StartTime.TotalMinutes);
        Assert.Equal(expectedDurationMinutes, visit.Duration.TotalMinutes);
        Assert.Equal(expectedStartMinutes + expectedDurationMinutes, visit.EndTime.TotalMinutes);
    }

    private SqliteManager CreateManagerWithOneRequirementSet()
    {
        var manager = new SqliteManager(_databasePath);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Existing nurse", Time.FromMinutes(480), [true, false, false, false, false])],
            [new PatientRequirements("Existing patient", Time.FromMinutes(60), 1)]);
        return manager;
    }

    private static void AssertExistingRequirementSet(SqliteManager manager)
    {
        var (nurses, patients) = manager.ReadInput();
        Assert.Equal("Existing nurse", Assert.Single(nurses).NurseName);
        Assert.Equal("Existing patient", Assert.Single(patients).PatientName);
    }

    public void Dispose()
    {
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
