using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UltimateFlags.Abstraction.Config;

namespace UltimateFlags.Configuration.Config;

/// <summary>
///     Holds the <see cref="FlagsComplex" /> built from the current configuration and rebuilds it only when the
///     configuration is reloaded, instead of once per DI scope.
/// </summary>
public sealed class FlagsComplexProvider : IDisposable
{
    private readonly ILogger<FlagsComplexProvider> _logger;

    private readonly IDisposable? _changeSubscription;

    private volatile FlagsComplex _current;

    public FlagsComplexProvider(
        ILogger<FlagsComplexProvider> logger,
        IOptionsMonitor<UltimateFlagConfiguration> optionsMonitor)
    {
        _logger = logger;
        _current = optionsMonitor.CurrentValue.Flags.GetFlagsComplex();
        _changeSubscription = optionsMonitor.OnChange(_OnConfigurationChanged);
    }

    public FlagsComplex Current => _current;

    public void Dispose()
    {
        _changeSubscription?.Dispose();
    }

    private void _OnConfigurationChanged(UltimateFlagConfiguration configuration)
    {
        try
        {
            _current = configuration.Flags.GetFlagsComplex();
        }
        catch (Exception e)
        {
            // An invalid reload (e.g. duplicate ids or a missing parent) keeps the last valid flags.
            _logger.LogError(e, "Reloaded flag configuration is invalid; keeping the previous flags. {ErrorMessage}", e.Message);
        }
    }
}
