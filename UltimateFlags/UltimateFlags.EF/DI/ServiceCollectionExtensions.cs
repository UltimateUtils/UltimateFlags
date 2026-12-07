using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        IConfigurationSection configurationSection = configuration.GetSection(UltimateFlagConfiguration.SectionName);

        if (configurationSection.Exists())
            services.Configure<UltimateFlagConfiguration>(configurationSection);

        services._AddFlagDbContext<TContext>(optionsAction);

        // services.AddMemoryCache();
        services.AddSingleton<FlagCache>();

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
        IConfigurationSection configurationSection = configuration.GetSection(UltimateFlagConfiguration.SectionName);

        if (configurationSection.Exists())
            services.Configure<UltimateFlagConfiguration>(configurationSection);

        services._AddFlagDbContext<TContext>(optionsAction);

        // services.AddMemoryCache();
        services.AddSingleton<FlagCache>();

        services.AddScoped<IFlagQueryRepository, FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddSingleton<IFlagService, Services.Singleton.FlagService>();
        services.AddSingleton<IFlagCacheService, Services.Singleton.FlagCacheService>();
        services.AddSingleton<IFlagQueryService, Services.Singleton.FlagQueryService>();
        services.AddSingleton<IFlagCommandService, Services.Singleton.FlagCommandService>();

        return services;
    }

    // The library's repositories depend on FlagDbContext, so it is resolved as the very TContext instance of the scope
    // (one change tracker and one transaction shared with the app) instead of a second, separately constructed context.
    private static void _AddFlagDbContext<TContext>(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder>? optionsAction)
        where TContext : FlagDbContext
    {
        services.AddDbContext<TContext>(optionsAction);

        // AddDbContext<FlagDbContext> already registers FlagDbContext itself; aliasing it to itself would recurse.
        if (typeof(TContext) != typeof(FlagDbContext))
        {
            services.AddScoped<FlagDbContext>(serviceProvider => serviceProvider.GetRequiredService<TContext>());
        }
    }
}
