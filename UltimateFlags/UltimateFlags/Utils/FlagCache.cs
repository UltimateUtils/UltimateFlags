using Microsoft.Extensions.Caching.Memory;

namespace UltimateFlags.Utils;

/// <summary>
///     The in-process cache of IsOn results.
/// </summary>
/// <remarks>
///     Every invalidation bumps a generation number. A result read from the store is cached only if no invalidation
///     happened while it was being read; otherwise a value read before a write could be cached after the write cleared
///     the cache, and stay stale until it expires.
/// </remarks>
public class FlagCache
{
    private readonly Lock _lock = new();

    private long _generation;

    public MemoryCache Cache { get; } =
        new(
            new MemoryCacheOptions
            {
                SizeLimit = 1024,
            });

    /// <summary>
    ///     Returns the cached result for the key, or reads it and caches it unless the cache was invalidated meanwhile.
    /// </summary>
    public bool GetOrRead(string key, Func<bool> read, MemoryCacheEntryOptions entryOptions)
    {
        if (Cache.TryGetValue(key, out bool cached))
            return cached;

        long generation = _GetGeneration();
        bool isOn = read();
        _SetUnlessInvalidatedSince(key, isOn, generation, entryOptions);

        return isOn;
    }

    /// <inheritdoc cref="GetOrRead" />
    public async Task<bool> GetOrReadAsync(string key, Func<Task<bool>> readAsync, MemoryCacheEntryOptions entryOptions)
    {
        if (Cache.TryGetValue(key, out bool cached))
            return cached;

        long generation = _GetGeneration();
        bool isOn = await readAsync();
        _SetUnlessInvalidatedSince(key, isOn, generation, entryOptions);

        return isOn;
    }

    /// <summary>
    ///     Removes one cached result. Reads in flight when this is called do not cache their results.
    /// </summary>
    public void Evict(string key)
    {
        lock (_lock)
        {
            _generation++;
            Cache.Remove(key);
        }
    }

    /// <summary>
    ///     Removes every cached result. Reads in flight when this is called do not cache their results.
    /// </summary>
    public void Invalidate()
    {
        lock (_lock)
        {
            _generation++;
            Cache.Clear();
        }
    }

    private long _GetGeneration()
    {
        lock (_lock)
        {
            return _generation;
        }
    }

    // The check and the write are done under the lock that Invalidate takes, so an invalidation cannot slip in between.
    private void _SetUnlessInvalidatedSince(string key, bool isOn, long generation, MemoryCacheEntryOptions entryOptions)
    {
        lock (_lock)
        {
            if (_generation == generation)
                Cache.Set(key, isOn, entryOptions);
        }
    }
}
