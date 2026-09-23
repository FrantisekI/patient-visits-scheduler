using PatientVisitsScheduler.Infrastructure;
using PatientVisitsScheduler.Infrastructure.Exporting;
using PatientVisitsScheduler.Infrastructure.FileReading;
using PatientVisitsScheduler.Infrastructure.Solving;

namespace PatientVisitsScheduler.Tests;

public class StrategyRegistryTests
{
    [Fact]
    public void Register_DuplicateKey_Throws()
    {
        var registry = new StrategyRegistry<TestStrategy>();
        registry.Register(new TestStrategy("test"));

        Assert.Throws<ArgumentException>(() => registry.Register(new TestStrategy("test")));
    }

    [Fact]
    public void Replace_ExistingKey_ReplacesTheStrategy()
    {
        var original = new TestStrategy("test");
        var replacement = new TestStrategy("test");
        var registry = new StrategyRegistry<TestStrategy>();
        registry.Register(original);

        registry.Replace(replacement);

        Assert.Same(replacement, registry.GetStrategy("test"));
    }

    [Fact]
    public void Register_AndGetStrategy_AreCaseInsensitive()
    {
        var strategy = new TestStrategy("Basic-Read");
        var registry = new StrategyRegistry<TestStrategy>();

        registry.Register(strategy);

        Assert.Same(strategy, registry.GetStrategy("basic-read"));
        Assert.Throws<ArgumentException>(() => registry.Register(new TestStrategy("BASIC-READ")));
    }

    [Fact]
    public void GetAll_ReturnsEveryRegisteredStrategy()
    {
        var first = new TestStrategy("first");
        var second = new TestStrategy("second");
        var registry = new StrategyRegistry<TestStrategy>();
        registry.Register(first);
        registry.Register(second);

        var strategies = registry.GetAll().ToList();

        Assert.Equal(2, strategies.Count);
        Assert.Contains(first, strategies);
        Assert.Contains(second, strategies);
    }

    [Fact]
    public void Replace_MissingKey_ThrowsWithTheStrategyParameterName()
    {
        var registry = new StrategyRegistry<TestStrategy>();

        var exception = Assert.Throws<ArgumentException>(() =>
            registry.Replace(new TestStrategy("missing")));

        Assert.Equal("strategy", exception.ParamName);
        Assert.Contains("not registered", exception.Message);
    }

    [Fact]
    public void GetStrategy_MissingKey_ListsAvailableStrategies()
    {
        var registry = new StrategyRegistry<TestStrategy>();
        registry.Register(new TestStrategy("first"));
        registry.Register(new TestStrategy("second"));

        var exception = Assert.Throws<ArgumentException>(() => registry.GetStrategy("missing"));

        Assert.Equal("key", exception.ParamName);
        Assert.Contains("first", exception.Message);
        Assert.Contains("second", exception.Message);
    }

    [Fact]
    public void Register_AndReplace_NullStrategy_ThrowArgumentNullException()
    {
        var registry = new StrategyRegistry<TestStrategy>();

        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
        Assert.Throws<ArgumentNullException>(() => registry.Replace(null!));
    }

    [Fact]
    public void ConcreteRegistries_ExposeEveryBuiltInStrategyUsedByTheApplication()
    {
        var loaderKeys = new LoaderStrategyRegistry().GetAll().Select(strategy => strategy.Key).Order().ToArray();
        var exportKeys = new ExportStrategyRegistry().GetAll().Select(strategy => strategy.Key).Order().ToArray();
        var solverKeys = new SolverStrategyRegistry().GetAll().Select(strategy => strategy.Key).Order().ToArray();

        Assert.Equal(["basic-read", "sqlite-read"], loaderKeys);
        Assert.Equal(["basic-dump", "excel-nurse-timeline", "html-nurse-timeline",  "markdown", "sqlite-write"], exportKeys);
        Assert.Equal(["basic-nurse-patient-solver"], solverKeys);
    }

    private sealed class TestStrategy(string key) : IStrategyType
    {
        public string Key => key;
        public string DisplayName => "Test strategy";
    }
}
