using PatientVisitsScheduler.Infrastructure;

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

    private sealed class TestStrategy(string key) : IStrategyType
    {
        public string Key => key;
        public string DisplayName => "Test strategy";
    }
}
