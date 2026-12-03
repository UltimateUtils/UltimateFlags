using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UltimateFlags.Abstraction.Config;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.EF.Managers;
using UltimateFlags.Utils;

namespace UltimateFlags.EF.Services.Singleton;

internal class FlagCacheService : IFlagCacheService
{
    private readonly ILogger<FlagCacheService> _logger;

    private readonly IServiceScopeFactory _serviceScopeFactory;

    private readonly FlagCache _flagCache;

    private readonly MemoryCacheEntryOptions _flagCacheEntryOptions;

    public FlagCacheService(
        ILogger<FlagCacheService> logger,
        IServiceScopeFactory serviceScopeFactory,
        IOptions<UltimateFlagConfiguration> options,
        FlagCache flagCache)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
        _flagCache = flagCache;

        _flagCacheEntryOptions =
            new MemoryCacheEntryOptions
            {
                Size = 1,
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(options.Value.CacheTimeLimitInSec),
            };
    }

    public bool IsOn(string key)
    {
        return
            _flagCache.Cache
                .GetOrCreate(
                    key,
                    _ =>
                    {
                        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
                        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

                        return flagManager.IsOn(key);
                    },
                    _flagCacheEntryOptions);
    }

    public Task<bool> IsOnAsync(string key, CancellationToken cancellationToken = default)
    {
        return
            _flagCache.Cache
                .GetOrCreateAsync(
                    key,
                    async _ =>
                    {
                        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
                        IFlagManager flagManager = serviceScope.ServiceProvider.GetRequiredService<IFlagManager>();

                        return await flagManager.IsOnAsync(key, cancellationToken);
                    },
                    _flagCacheEntryOptions);
    }

    public void Evict(string key)
    {
        _flagCache.Cache.Remove(key);
    }

    public void Clear()
    {
        _flagCache.Cache.Clear();
    }
}
