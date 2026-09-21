using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Excel;
using PatientVisitsScheduler.Infrastructure.FileReading;
using PatientVisitsScheduler.Infrastructure.Solving;
using PatientVisitsScheduler.Sat;
using PatientVisitsScheduler.UiInterface;

namespace PatientVisitsScheduler.Tests;

public class ScheduleCalculationServiceTests
{
    [Fact]
    public void Calculate_UsesTheReaderRegisteredForTheDefaultKey()
    {
        var input = new ScheduleInput { Nurses = [], Patients = [] };
        var reader = new RecordingReader(input);
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Replace(reader);

        var expected = new ScheduleResult(true, [], []);
        var solverRegistry = new SolverStrategyRegistry();
        solverRegistry.Replace(new StubSolver(expected));
        var service = new ScheduleCalculationService(loaderRegistry, solverRegistry);

        var result = service.Calculate("input-from-test.xlsx");

        Assert.Equal("input-from-test.xlsx", reader.ReadPath);
        Assert.Same(expected, result);
    }

    [Fact]
    public void ReadInput_ForwardsSheetNameToTheSelectedReader()
    {
        var input = new ScheduleInput { Nurses = [], Patients = [] };
        var reader = new RecordingReader(input);
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Replace(reader);
        var manager = new ExcelManager("input-from-test.xlsx", registryRegistry: loaderRegistry);

        manager.ReadInput("Nurses");

        Assert.Equal("input-from-test.xlsx", reader.ReadPath);
        Assert.Equal("Nurses", reader.Options?.SheetName);
    }

    private sealed class RecordingReader(ScheduleInput input) : IScheduleInputLoaderStrategy
    {
        public string Key => "basic-read";
        public string DisplayName => "Test reader";
        public string[] SupportedExtensions => [".xlsx"];
        public string? ReadPath { get; private set; }

        public ReaderOptions? Options { get; private set; }

        public ScheduleInput Read(string filePath, ReaderOptions? readerOptions = null)
        {
            ReadPath = filePath;
            Options = readerOptions;
            return input;
        }
    }

    private sealed class StubSolver(ScheduleResult result) : ISolverConstraintsStrategy
    {
        public string Key => "basic-nurse-patient-solver";
        public string DisplayName => "Test solver";

        public ScheduleResult Solve(ScheduleInput input, CancellationToken cancellationToken = default) => result;
    }
}
