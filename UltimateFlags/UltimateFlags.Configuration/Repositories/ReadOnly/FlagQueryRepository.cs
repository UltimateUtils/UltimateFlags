using Microsoft.Extensions.Logging;
using UltimateFlags.Configuration.Config;

namespace UltimateFlags.Configuration.Repositories.ReadOnly;

/// <summary>
///     Reads the flags of the configuration as they were at registration; the queries are those of
///     <see cref="Repositories.FlagQueryRepository" />.
/// </summary>
public class FlagQueryRepository : Repositories.FlagQueryRepository
{
    public FlagQueryRepository(
        ILogger<FlagQueryRepository> logger,
        FlagsComplex flagsComplex)
        : base(logger, flagsComplex)
    {
    }
}
