namespace PatientVisitsScheduler.Infrastructure;

public interface IStrategyType
{
    public string Key { get; }
    string DisplayName { get; }
}

public class StrategyRegistry<T> where T : IStrategyType
{
    private readonly Dictionary<string, T> _strategies = 
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// In concrete strategy registry add to the constructor all the build in strategies.
    /// </summary>
    public StrategyRegistry() {}

    public void Register(T strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);

        if (!_strategies.TryAdd(strategy.Key, strategy))
        {
            throw new ArgumentException($"A strategy with key '{strategy.Key}' is already registered.", nameof(strategy));
        }
    }

    /// <summary>
    /// If strategy with the same name exists, replace it with the new one
    /// </summary>
    /// <param name="strategy">Strategy object</param>
    /// <exception cref="ArgumentException">When the strategy is not in the currently registered ones, it throws - nothing to replace</exception>
    public void Replace(T strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);

        if (!_strategies.ContainsKey(strategy.Key))
        {
            throw new ArgumentException($"Strategy '{strategy.Key}' is not registered and cannot be replaced.", nameof(strategy));
        }

        _strategies[strategy.Key] = strategy;
    }

    /// <summary>
    /// Lookup an Strategy in a registry and return it, if not existent, throw.
    /// </summary>
    /// <param name="key">Unique identifier of a strategy you want to select (strategy should be added via `Register`)</param>
    /// <returns>Strategy that corresponds to the given key.</returns>
    /// <exception cref="ArgumentException">When the strategy name (key) is not in known strategies</exception>
    public T GetStrategy(string key)
    {
        if (_strategies.TryGetValue(key, out var strategy))
        {
            return strategy;
        }

        throw new ArgumentException($"Strategy '{key}' not found. Available strategies: {string.Join(", ", _strategies.Keys)}", nameof(key));
    }

    public IEnumerable<T> GetAll() => _strategies.Values;
}
