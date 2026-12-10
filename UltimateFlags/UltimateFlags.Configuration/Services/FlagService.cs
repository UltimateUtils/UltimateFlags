using Microsoft.Extensions.Logging;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.Managers;
using UltimateFlags.Configuration.Utils;

namespace UltimateFlags.Configuration.Services;

internal class FlagService : IFlagService
{
    private readonly ILogger<FlagService> _logger;

    private readonly IFlagManager _flagManager;

    public FlagService(
        ILogger<FlagService> logger,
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
}
