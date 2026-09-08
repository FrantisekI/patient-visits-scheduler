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

    /// <summary>
    /// Lookup an Excel writing strategy in a registry and return it, if not existent, throw.
    /// </summary>
    /// <param name="key">Unique identifier of a strategy you want to select (strategy should be added via `Register`)</param>
    /// <returns>Excel writer strategy that corresponds to the given key.</returns>
    /// <exception cref="ArgumentException">When the strategy name (key) is not in known strategies</exception>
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
