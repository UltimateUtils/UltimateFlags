using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UltimateFlags.Abstraction.Config;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.EF.Db;
using UltimateFlags.EF.Managers;
using UltimateFlags.EF.Repositories;
using UltimateFlags.EF.Services;
using UltimateFlags.Utils;

namespace UltimateFlags.EF.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUltimateFlags<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<DbContextOptionsBuilder>? optionsAction)
        where TContext : FlagDbContext
    {
        services._AddUltimateFlagConfiguration(configuration);

        services._AddFlagDbContext<TContext>(optionsAction);

        services.AddSingleton<FlagCache>();
        services.AddSingleton<FlagCacheInvalidator>();

        services.AddScoped<IFlagQueryRepository, FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddScoped<IFlagService, FlagService>();
        services.AddScoped<IFlagCacheService, FlagCacheService>();
        services.AddScoped<IFlagQueryService, FlagQueryService>();
        services.AddScoped<IFlagCommandService, FlagCommandService>();

        return services;
    }

    public static IServiceCollection AddSingletonUltimateFlags<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<DbContextOptionsBuilder>? optionsAction)
        where TContext : FlagDbContext
    {
        services._AddUltimateFlagConfiguration(configuration);

        services._AddFlagDbContext<TContext>(optionsAction);

        services.AddSingleton<FlagCache>();
        services.AddSingleton<FlagCacheInvalidator>();

        services.AddScoped<IFlagQueryRepository, FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddSingleton<IFlagService, Services.Singleton.FlagService>();
        services.AddSingleton<IFlagCacheService, Services.Singleton.FlagCacheService>();
        services.AddSingleton<IFlagQueryService, Services.Singleton.FlagQueryService>();
        services.AddSingleton<IFlagCommandService, Services.Singleton.FlagCommandService>();

        return services;
    }

    private static void _AddUltimateFlagConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection configurationSection = configuration.GetSection(UltimateFlagConfiguration.SectionName);

        OptionsBuilder<UltimateFlagConfiguration> optionsBuilder = services.AddOptions<UltimateFlagConfiguration>();

        if (configurationSection.Exists())
            optionsBuilder.Bind(configurationSection);

        // Checked when the host starts (ValidateOnStart), or else on the first read of the options.
        optionsBuilder
            .Validate(
                ultimateFlagConfiguration => ultimateFlagConfiguration.CacheTimeLimitInSec >= 0,
                $"{UltimateFlagConfiguration.SectionName}:{nameof(UltimateFlagConfiguration.CacheTimeLimitInSec)} must be 0 (cache off) or greater.")
            .ValidateOnStart();
    }

    // The library's repositories depend on FlagDbContext, so it is resolved as the very TContext instance of the scope
    // (one change tracker and one transaction shared with the app) instead of a second, separately constructed context.
    private static void _AddFlagDbContext<TContext>(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder>? optionsAction)
        where TContext : FlagDbContext
    {
        // FlagCacheInvalidator watches the context's transactions so that a flag write inside an application transaction
        // clears the IsOn cache again when it commits.
        services.AddDbContext<TContext>(
            (serviceProvider, options) =>
            {
                optionsAction?.Invoke(options);
                options.AddInterceptors(serviceProvider.GetRequiredService<FlagCacheInvalidator>());
            });

        // AddDbContext<FlagDbContext> already registers FlagDbContext itself; aliasing it to itself would recurse.
        if (typeof(TContext) != typeof(FlagDbContext))
        {
            services.AddScoped<FlagDbContext>(serviceProvider => serviceProvider.GetRequiredService<TContext>());
        }
    }
}
