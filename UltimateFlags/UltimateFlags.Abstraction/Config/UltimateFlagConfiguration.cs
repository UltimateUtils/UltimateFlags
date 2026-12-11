using UltimateFlags.Abstraction.Entities;

namespace UltimateFlags.Abstraction.Config;

public record UltimateFlagConfiguration
{
    public const string SectionName = "UltimateFlags";

    /// <summary>
    ///     How long, in seconds, an IsOn result stays in the IFlagCacheService cache.
    ///     0 turns the cache off, so every call reads the flags.
    ///     A negative value is rejected when the options are validated.
    /// </summary>
    public int CacheTimeLimitInSec { get; init; } = 60;

    public IEnumerable<Flag>? Flags { get; init; }
}
