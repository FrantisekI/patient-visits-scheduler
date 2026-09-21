using PatientVisitsScheduler.Data;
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
        loaderRegistry.Register(reader);

        var expected = new ScheduleResult(true, [], []);
        var solverRegistry = new SolverStrategyRegistry();
        solverRegistry.Register(new StubSolver(expected));
        var service = new ScheduleCalculationService(loaderRegistry, solverRegistry);

        var result = service.Calculate("input-from-test.xlsx");

        Assert.Equal("input-from-test.xlsx", reader.ReadPath);
        Assert.Same(expected, result);
    }

    private sealed class RecordingReader(ScheduleInput input) : IScheduleInputLoaderStrategy
    {
        public string Key => "basic-read";
        public string DisplayName => "Test reader";
        public string[] SupportedExtensions => [".xlsx"];
        public string? ReadPath { get; private set; }

        public ScheduleInput Read(string filePath)
        {
            ReadPath = filePath;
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
