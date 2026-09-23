using ClosedXML.Excel;
using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Database;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.FileReading;
using PatientVisitsScheduler.Infrastructure.FileManagement;

namespace PatientVisitsScheduler.Tests;

public sealed class ScheduleFileManagerTests : IDisposable
{
    private readonly string _workbookPath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.xlsx");
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.sqlite");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_WithBlankPath_ThrowsArgumentException(string? path)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() => new ScheduleFileManager(path!));

        Assert.Equal("filePath", exception.ParamName);
    }

    [Fact]
    public void ReadInput_DelegatesPathAndSheetNameToTheSelectedReader()
    {
        var expectedInput = new ScheduleInput { Nurses = [], Patients = [] };
        var reader = new RecordingReader(expectedInput);
        var loaders = new LoaderStrategyRegistry();
        loaders.Replace(reader);
        var manager = new ScheduleFileManager(_workbookPath, loaderRegistry: loaders);

        var (nurses, patients) = manager.ReadInput("Requirements");

        Assert.Equal(_workbookPath, reader.FilePath);
        Assert.Equal("Requirements", reader.Options?.SheetName);
        Assert.Same(expectedInput.Nurses, nurses);
        Assert.Same(expectedInput.Patients, patients);
    }

    [Fact]
    public void ReadInput_WhenTheSelectedReaderFails_PropagatesTheOriginalException()
    {
        var expected = new InvalidDataException("Invalid input file.");
        var reader = new RecordingReader(new ScheduleInput { Nurses = [], Patients = [] }, exception: expected);
        var loaders = new LoaderStrategyRegistry();
        loaders.Replace(reader);
        var manager = new ScheduleFileManager(_workbookPath, loaderRegistry: loaders);

        var actual = Assert.Throws<InvalidDataException>(() => manager.ReadInput());

        Assert.Same(expected, actual);
        Assert.Equal(_workbookPath, reader.FilePath);
    }

    [Fact]
    public void ReadInput_WithUnknownStrategy_ThrowsBeforeReading()
    {
        var reader = new RecordingReader(new ScheduleInput { Nurses = [], Patients = [] });
        var loaders = new LoaderStrategyRegistry();
        loaders.Replace(reader);
        var manager = new ScheduleFileManager(_workbookPath, loaderRegistry: loaders);

        var exception = Assert.Throws<ArgumentException>(() =>
            manager.ReadInput(strategyKey: "missing-reader"));

        Assert.Equal("key", exception.ParamName);
        Assert.Null(reader.FilePath);
    }

    [Fact]
    public void ExportSchedule_DelegatesTheRequestedSheetNameToTheStrategy()
    {
        using (var workbook = new XLWorkbook())
        {
            workbook.Worksheets.Add("Schedule");
            workbook.Worksheets.Add("Schedule (2)");
            workbook.SaveAs(_workbookPath);
        }

        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx");
        var manager = new ScheduleFileManager(_workbookPath, exportRegistry: CreateExportRegistry(strategy));
        var schedule = new ScheduleResult(true, [], []);
        var options = new ExportOptions(new DateOnly(2026, 1, 5), "Schedule");

        manager.ExportSchedule(schedule, options: options);

        Assert.Equal(_workbookPath, strategy.EditPath);
        Assert.Same(schedule, strategy.EditedSchedule);
        Assert.Equal(new DateOnly(2026, 1, 5), strategy.EditOptions?.WeekStartDate);
        Assert.Equal("Schedule", strategy.EditOptions?.SheetName);
    }

    [Fact]
    public void ExportSchedule_WithUnsupportedExtension_ThrowsBeforeCallingStrategy()
    {
        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx");
        var manager = new ScheduleFileManager("requirements.csv", exportRegistry: CreateExportRegistry(strategy));

        var exception = Assert.Throws<NotSupportedException>(() =>
            manager.ExportSchedule(new ScheduleResult(true, [], [])));

        Assert.Contains("cannot edit", exception.Message);
        Assert.Null(strategy.EditPath);
    }

    [Fact]
    public void ExportSchedule_WithMissingWorkbook_ThrowsFileNotFoundException()
    {
        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx");
        var manager = new ScheduleFileManager(_workbookPath, exportRegistry: CreateExportRegistry(strategy));

        var exception = Assert.Throws<FileNotFoundException>(() =>
            manager.ExportSchedule(new ScheduleResult(true, [], [])));

        Assert.Equal(_workbookPath, exception.FileName);
        Assert.Null(strategy.EditPath);
    }

    [Fact]
    public void ExportSchedule_WhenStrategyFails_PropagatesTheOriginalException()
    {
        using (var workbook = new XLWorkbook())
        {
            workbook.AddWorksheet("Input");
            workbook.SaveAs(_workbookPath);
        }

        var expected = new IOException("Export failed.");
        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx", editException: expected);
        var manager = new ScheduleFileManager(_workbookPath, exportRegistry: CreateExportRegistry(strategy));

        var actual = Assert.Throws<IOException>(() =>
            manager.ExportSchedule(new ScheduleResult(true, [], [])));

        Assert.Same(expected, actual);
        Assert.Equal(_workbookPath, strategy.EditPath);
    }

    [Fact]
    public void CreateFileWithSchedule_DelegatesScheduleAndOptionsToStrategy()
    {
        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx");
        var manager = new ScheduleFileManager(_workbookPath, exportRegistry: CreateExportRegistry(strategy));
        var schedule = new ScheduleResult(true, [], []);
        var options = new ExportOptions(new DateOnly(2026, 2, 2), "Downloaded schedule");

        manager.CreateFileWithSchedule(schedule, options: options);

        Assert.Equal(_workbookPath, strategy.CreatePath);
        Assert.Same(schedule, strategy.CreatedSchedule);
        Assert.Same(options, strategy.CreateOptions);
    }

    [Fact]
    public void CreateFileWithSchedule_WhenStrategyCannotCreate_ThrowsWithoutCallingIt()
    {
        var strategy = new RecordingExportStrategy([".xlsx"], null);
        var manager = new ScheduleFileManager(_workbookPath, exportRegistry: CreateExportRegistry(strategy));

        var exception = Assert.Throws<NotSupportedException>(() =>
        manager.CreateFileWithSchedule(new ScheduleResult(true, [], [])));

        Assert.Contains("cannot create", exception.Message);
        Assert.Null(strategy.CreatePath);
    }

    [Fact]
    public void CreateFileWithSchedule_WithUnsupportedTargetExtension_RefusesToCreateTheFile()
    {
        var unsupportedPath = Path.Combine(Path.GetTempPath(), $"scheduler-{Guid.NewGuid():N}.csv");
        try
        {
            var manager = new ScheduleFileManager(unsupportedPath);

            var exception = Assert.Throws<NotSupportedException>(() =>
                manager.CreateFileWithSchedule(new ScheduleResult(true, [], [])));

            Assert.Contains("cannot create", exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(unsupportedPath));
        }
        finally
        {
            if (File.Exists(unsupportedPath))
            {
                File.Delete(unsupportedPath);
            }
        }
    }

    [Fact]
    public void CreateFileWithSchedule_WhenStrategyFails_PropagatesTheOriginalException()
    {
        var expected = new IOException("Create failed.");
        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx", createException: expected);
        var manager = new ScheduleFileManager(_workbookPath, exportRegistry: CreateExportRegistry(strategy));

        var actual = Assert.Throws<IOException>(() =>
            manager.CreateFileWithSchedule(new ScheduleResult(true, [], [])));

        Assert.Same(expected, actual);
        Assert.Equal(_workbookPath, strategy.CreatePath);
    }

    [Theory]
    [InlineData("requirements.xlsx", true)]
    [InlineData("requirements.XLSX", true)]
    [InlineData("requirements.csv", false)]
    public void CanEdit_UsesTheStrategyExtensionsCaseInsensitively(string path, bool expected)
    {
        var strategy = new RecordingExportStrategy([".xlsx"], ".xlsx");
        var manager = new ScheduleFileManager(path, exportRegistry: CreateExportRegistry(strategy));

        Assert.Equal(expected, manager.CanEdit());
    }

    [Fact]
    public void ExportSchedule_WithSqliteStrategy_WritesToTheSelectedDatabase()
    {
        var database = new SqliteManager(_databasePath);
        database.InitializeDatabase();
        database.SaveInput(
            [new NurseRequirements("Ada", Time.FromMinutes(480), [true, true, true, true, true])],
            [new PatientRequirements("Ben", Time.FromMinutes(60), 1)]);
        var (nurses, patients) = database.ReadInput();
        var schedule = new ScheduleResult(
            true,
            [new ScheduledVisit(0, nurses[0], patients[0], Time.FromMinutes(420), Time.FromMinutes(60))],
            []);
        var manager = new ScheduleFileManager(_databasePath);

        Assert.True(manager.CanEdit("sqlite-write"));

        manager.ExportSchedule(schedule, "sqlite-write");

        Assert.Single(database.ReadSchedule());
    }

    private static ExportStrategyRegistry CreateExportRegistry(RecordingExportStrategy strategy)
    {
        var registry = new ExportStrategyRegistry();
        registry.Replace(strategy);
        return registry;
    }

    public void Dispose()
    {
        if (File.Exists(_workbookPath))
        {
            File.Delete(_workbookPath);
        }

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }

    private sealed class RecordingReader(ScheduleInput input, Exception? exception = null) : IScheduleInputLoaderStrategy
    {
        public string Key => "basic-read";
        public string DisplayName => "Recording reader";
        public string[] SupportedExtensions => [".xlsx"];
        public string? FilePath { get; private set; }
        public ReaderOptions? Options { get; private set; }

        public ScheduleInput Read(string filePath, ReaderOptions? readerOptions = null)
        {
            FilePath = filePath;
            Options = readerOptions;
            if (exception is not null)
            {
                throw exception;
            }
            return input;
        }
    }

    private sealed class RecordingExportStrategy(
        string[] supportedEditExtensions,
        string? defaultCreateExtension,
        Exception? editException = null,
        Exception? createException = null) : IScheduleExportStrategy
    {
        public string Key => "basic-dump";
        public string DisplayName => "Recording exporter";
        public string[] SupportedEditExtensions => supportedEditExtensions;
        public string? DefaultCreateExtension => defaultCreateExtension;
        public string? EditPath { get; private set; }
        public ScheduleResult? EditedSchedule { get; private set; }
        public ExportOptions? EditOptions { get; private set; }
        public string? CreatePath { get; private set; }
        public ScheduleResult? CreatedSchedule { get; private set; }
        public ExportOptions? CreateOptions { get; private set; }

        public void Edit(string path, ScheduleResult schedule, ExportOptions options)
        {
            EditPath = path;
            EditedSchedule = schedule;
            EditOptions = options;
            if (editException is not null)
            {
                throw editException;
            }
        }

        public void CreateNew(string path, ScheduleResult schedule, ExportOptions options)
        {
            CreatePath = path;
            CreatedSchedule = schedule;
            CreateOptions = options;
            if (createException is not null)
            {
                throw createException;
            }
        }
    }
}
