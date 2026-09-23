using Microsoft.Data.Sqlite;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Database;
using PatientVisitsScheduler.Database.Strategies;
using PatientVisitsScheduler.Infrastructure.Exporting;

namespace PatientVisitsScheduler.Tests;

public sealed class SqliteScheduleStrategiesTests : IDisposable
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.sqlite");
    private readonly string _unsupportedPath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.txt");

    [Fact]
    public void Reader_ReadsRequirementsFromExistingSqliteDatabase()
    {
        CreateDatabase(_databasePath);

        var input = new SqliteScheduleInputLoaderStrategy().Read(_databasePath);

        var nurse = Assert.Single(input.Nurses);
        Assert.Equal("Ada", nurse.NurseName);
        Assert.Equal([true, false, true, false, false], nurse.AvailableDays);
        var patient = Assert.Single(input.Patients);
        Assert.Equal("Ben", patient.PatientName);
        Assert.Equal(60, patient.MinVisitsTimePerWeek.TotalMinutes);
        Assert.Equal(1, patient.MinVisitsCount);
    }

    [Fact]
    public void Reader_WithUnsupportedExtension_RejectsTheExistingDatabase()
    {
        CreateDatabase(_unsupportedPath);

        var exception = Assert.Throws<InvalidDataException>(() =>
            new SqliteScheduleInputLoaderStrategy().Read(_unsupportedPath));

        Assert.Contains("Unsupported", exception.Message);
    }

    [Fact]
    public void Reader_WithBlankOrMissingPath_ThrowsAUsefulException()
    {
        var reader = new SqliteScheduleInputLoaderStrategy();

        Assert.Throws<ArgumentException>(() => reader.Read(" "));

        var exception = Assert.Throws<FileNotFoundException>(() => reader.Read(_databasePath));
        Assert.Equal(_databasePath, exception.FileName);
    }

    [Fact]
    public void Reader_WhenDatabaseDoesNotContainTheSchedulerSchema_ReportsInvalidData()
    {
        CreateEmptySqliteDatabase(_databasePath);

        var exception = Assert.Throws<InvalidDataException>(() =>
            new SqliteScheduleInputLoaderStrategy().Read(_databasePath));

        Assert.Contains("schema", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Writer_Edit_ReplacesTheScheduleInAnExistingDatabase()
    {
        var database = CreateDatabase(_databasePath);
        var (nurses, patients) = database.ReadInput();
        var schedule = new ScheduleResult(
            true,
            [new ScheduledVisit(2, nurses[0], patients[0], Time.FromMinutes(480), Time.FromMinutes(60))],
            []);

        new SqliteScheduleWriter().Edit(
            _databasePath,
            schedule,
            new ExportOptions(new DateOnly(2026, 1, 5)));

        var visit = Assert.Single(database.ReadSchedule());
        Assert.Equal(2, visit.Day);
        Assert.Equal("Ada", visit.Nurse.NurseName);
        Assert.Equal("Ben", visit.Patient.PatientName);
        Assert.Equal(480, visit.StartTime.TotalMinutes);
        Assert.Equal(60, visit.Duration.TotalMinutes);
    }

    [Fact]
    public void Writer_Edit_WithUnsupportedExtension_RejectsTheExistingDatabase()
    {
        var database = CreateDatabase(_databasePath);
        var (nurses, patients) = database.ReadInput();
        File.Move(_databasePath, _unsupportedPath);
        var schedule = new ScheduleResult(
            true,
            [new ScheduledVisit(2, nurses[0], patients[0], Time.FromMinutes(480), Time.FromMinutes(60))],
            []);

        var exception = Assert.Throws<InvalidDataException>(() =>
            new SqliteScheduleWriter().Edit(
                _unsupportedPath,
                schedule,
                new ExportOptions(new DateOnly(2026, 1, 5))));

        Assert.Contains("Unsupported", exception.Message);
    }

    [Fact]
    public void Writer_ValidatesArgumentsAndRefusesToCreateIndependentDatabase()
    {
        var writer = new SqliteScheduleWriter();
        var options = new ExportOptions(new DateOnly(2026, 1, 5));
        var schedule = new ScheduleResult(true, [], []);

        Assert.Throws<ArgumentException>(() => writer.Edit(" ", schedule, options));
        Assert.Throws<ArgumentNullException>(() => writer.Edit(_databasePath, null!, options));
        Assert.Throws<FileNotFoundException>(() => writer.Edit(_databasePath, schedule, options));
        Assert.Throws<NotSupportedException>(() => writer.CreateNew(_databasePath, schedule, options));
    }

    [Fact]
    public void Writer_WhenDatabaseDoesNotContainTheSchedulerSchema_ReportsInvalidData()
    {
        CreateEmptySqliteDatabase(_databasePath);

        var exception = Assert.Throws<InvalidDataException>(() =>
            new SqliteScheduleWriter().Edit(
                _databasePath,
                new ScheduleResult(true, [], []),
                new ExportOptions(new DateOnly(2026, 1, 5))));

        Assert.Contains("schema", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static SqliteManager CreateDatabase(string path)
    {
        var manager = new SqliteManager(path);
        manager.InitializeDatabase();
        manager.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(240), [true, false, true, false, false])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        return manager;
    }

    private static void CreateEmptySqliteDatabase(string path)
    {
        using var connection = new SqliteConnection($"Data Source={path}");
        connection.Open();
    }

    public void Dispose()
    {
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }

        if (File.Exists(_unsupportedPath))
        {
            File.Delete(_unsupportedPath);
        }
    }
}
