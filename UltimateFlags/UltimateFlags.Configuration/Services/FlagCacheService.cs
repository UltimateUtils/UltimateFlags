using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.Managers;
using UltimateFlags.Configuration.Utils;

namespace UltimateFlags.Configuration.Services;

internal class FlagCacheService : IFlagCacheService
{
    private readonly ILogger<FlagCacheService> _logger;

    private readonly IFlagManager _flagManager;

    public FlagCacheService(
        ILogger<FlagCacheService> logger,
        IFlagManager flagManager)
    {
        _logger = logger;
        _flagManager = flagManager;
    }

    public bool IsOn(string key)
    {
        return _flagManager.IsOn(key);
    }

    public Task<bool> IsOnAsync(string key, CancellationToken cancellationToken = default)
    {
        return CompletedTasks.From(() => IsOn(key), cancellationToken);
    }

    public void Evict(string key)
    {
        // Nothing is cached: the flags are read from the configuration in memory.
    }

    public void Clear()
    {
        // Nothing is cached: the flags are read from the configuration in memory.
    }
}
