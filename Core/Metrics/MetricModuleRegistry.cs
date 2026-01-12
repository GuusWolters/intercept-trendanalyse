namespace Core.Metrics;

public class MetricModuleRegistry
{
    private readonly Dictionary<string, IMetricModule> _modules = new();

    public MetricModuleRegistry(IEnumerable<IMetricModule> modules)
    {
        foreach (var module in modules)
        {
            _modules[module.ModuleName] = module;
        }
    }

    public IMetricModule? GetModule(string name) => 
        _modules.TryGetValue(name, out var module) ? module : null;

    public IReadOnlyDictionary<string, IMetricModule> GetAllModules() => _modules;
}