using PatientVisitsScheduler.Data;
using PatientVisitsScheduler.Infrastructure.FileManagement;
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
        var manager = new ScheduleFileManager("input-from-test.xlsx", loaderRegistry: loaderRegistry);

        manager.ReadInput("Nurses");

        Assert.Equal("input-from-test.xlsx", reader.ReadPath);
        Assert.Equal("Nurses", reader.Options?.SheetName);
    }

    [Fact]
    public void Calculate_ReportsProgressAndForwardsBothSelectedStrategyKeys()
    {
        var input = new ScheduleInput { Nurses = [], Patients = [] };
        var reader = new RecordingReader(input, "custom-reader");
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Register(reader);

        var expected = new ScheduleResult(true, [], []);
        var solver = new StubSolver(expected, "custom-solver");
        var solverRegistry = new SolverStrategyRegistry();
        solverRegistry.Register(solver);
        var progress = new CollectingProgress();
        var service = new ScheduleCalculationService(loaderRegistry, solverRegistry);

        var result = service.Calculate(
            "custom-input.xlsx",
            progress,
            readerStrategyKey: "custom-reader",
            solverStrategyKey: "custom-solver");

        Assert.Same(expected, result);
        Assert.Equal("custom-input.xlsx", reader.ReadPath);
        Assert.Same(input, solver.Input);
        Assert.Collection(progress.Values,
            item => Assert.Equal(ScheduleCalculationStage.ReadingWorkbook, item.Stage),
            item => Assert.Equal(ScheduleCalculationStage.BuildingModel, item.Stage),
            item => Assert.Equal(ScheduleCalculationStage.Solving, item.Stage));
    }

    [Fact]
    public void Calculate_WithPreCancelledToken_StopsBeforeReadingTheWorkbook()
    {
        var reader = new RecordingReader(new ScheduleInput { Nurses = [], Patients = [] });
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Replace(reader);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var service = new ScheduleCalculationService(loaderRegistry);

        Assert.Throws<OperationCanceledException>(() =>
            service.Calculate("input-from-test.xlsx", cancellationToken: cancellation.Token));

        Assert.Null(reader.ReadPath);
    }

    [Fact]
    public void Calculate_WhenCancelledAfterReading_StopsBeforeBuildingOrSolving()
    {
        using var cancellation = new CancellationTokenSource();
        var reader = new RecordingReader(
            new ScheduleInput { Nurses = [], Patients = [] },
            onRead: cancellation.Cancel);
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Replace(reader);
        var solver = new StubSolver(new ScheduleResult(true, [], []));
        var solverRegistry = new SolverStrategyRegistry();
        solverRegistry.Replace(solver);
        var progress = new CollectingProgress();
        var service = new ScheduleCalculationService(loaderRegistry, solverRegistry);

        Assert.Throws<OperationCanceledException>(() =>
            service.Calculate("input-from-test.xlsx", progress, cancellation.Token));

        Assert.Equal("input-from-test.xlsx", reader.ReadPath);
        Assert.Null(solver.Input);
        var progressItem = Assert.Single(progress.Values);
        Assert.Equal(ScheduleCalculationStage.ReadingWorkbook, progressItem.Stage);
    }

    [Fact]
    public void Calculate_WhenReaderFails_PropagatesTheErrorWithoutInvokingTheSolver()
    {
        var expected = new InvalidDataException("Invalid input workbook.");
        var reader = new RecordingReader(
            new ScheduleInput { Nurses = [], Patients = [] },
            exception: expected);
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Replace(reader);
        var solver = new StubSolver(new ScheduleResult(true, [], []));
        var solverRegistry = new SolverStrategyRegistry();
        solverRegistry.Replace(solver);
        var progress = new CollectingProgress();
        var service = new ScheduleCalculationService(loaderRegistry, solverRegistry);

        var actual = Assert.Throws<InvalidDataException>(() =>
            service.Calculate("input-from-test.xlsx", progress));

        Assert.Same(expected, actual);
        Assert.Null(solver.Input);
        Assert.Collection(progress.Values,
            item => Assert.Equal(ScheduleCalculationStage.ReadingWorkbook, item.Stage));
    }

    [Fact]
    public void Calculate_WhenSolverFails_PropagatesTheErrorAfterReportingSolving()
    {
        var input = new ScheduleInput { Nurses = [], Patients = [] };
        var reader = new RecordingReader(input);
        var loaderRegistry = new LoaderStrategyRegistry();
        loaderRegistry.Replace(reader);
        var expected = new InvalidOperationException("Solver failed.");
        var solver = new StubSolver(new ScheduleResult(true, [], []), exception: expected);
        var solverRegistry = new SolverStrategyRegistry();
        solverRegistry.Replace(solver);
        var progress = new CollectingProgress();
        var service = new ScheduleCalculationService(loaderRegistry, solverRegistry);

        var actual = Assert.Throws<InvalidOperationException>(() =>
            service.Calculate("input-from-test.xlsx", progress));

        Assert.Same(expected, actual);
        Assert.Same(input, solver.Input);
        Assert.Collection(progress.Values,
            item => Assert.Equal(ScheduleCalculationStage.ReadingWorkbook, item.Stage),
            item => Assert.Equal(ScheduleCalculationStage.BuildingModel, item.Stage),
            item => Assert.Equal(ScheduleCalculationStage.Solving, item.Stage));
    }

    private sealed class RecordingReader(
        ScheduleInput input,
        string key = "basic-read",
        Action? onRead = null,
        Exception? exception = null) : IScheduleInputLoaderStrategy
    {
        public string Key => key;
        public string DisplayName => "Test reader";
        public string[] SupportedExtensions => [".xlsx"];
        public string? ReadPath { get; private set; }

        public ReaderOptions? Options { get; private set; }

        public ScheduleInput Read(string filePath, ReaderOptions? readerOptions = null)
        {
            ReadPath = filePath;
            Options = readerOptions;
            onRead?.Invoke();
            if (exception is not null)
            {
                throw exception;
            }
            return input;
        }
    }

    private sealed class StubSolver(
        ScheduleResult result,
        string key = "basic-nurse-patient-solver",
        Exception? exception = null) : ISolverConstraintsStrategy
    {
        public string Key => key;
        public string DisplayName => "Test solver";
        public ScheduleInput? Input { get; private set; }

        public ScheduleResult Solve(
            ScheduleInput input,
            CancellationToken cancellationToken = default,
            TimeSpan? maximumExecutionTime = null)
        {
            Input = input;
            if (exception is not null)
            {
                throw exception;
            }
            return result;
        }
    }

    private sealed class CollectingProgress : IProgress<ScheduleCalculationProgress>
    {
        public List<ScheduleCalculationProgress> Values { get; } = [];

        public void Report(ScheduleCalculationProgress value) => Values.Add(value);
    }
}
