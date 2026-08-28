using PatientVisitsScheduler.Excel.Strategies;

namespace PatientVisitsScheduler.Excel;

/// <summary>
/// Registry holding available export strategies.
/// </summary>
public class ExportStrategyRegistry
{
    private readonly Dictionary<string, IScheduleExportStrategy> _strategies = 
        new(StringComparer.OrdinalIgnoreCase);

    public ExportStrategyRegistry()
    {
        // Register built-in strategies
        Register(new BasicDumpExportStrategy());
    }

    public void Register(IScheduleExportStrategy strategy)
    {
        _strategies[strategy.Key] = strategy;
    }

    public IScheduleExportStrategy GetStrategy(string key)
    {
        if (_strategies.TryGetValue(key, out var strategy))
        {
            return strategy;
        }

        throw new ArgumentException($"Export strategy '{key}' not found. Available strategies: {string.Join(", ", _strategies.Keys)}");
    }

    public IEnumerable<IScheduleExportStrategy> GetAll() => _strategies.Values;
}
