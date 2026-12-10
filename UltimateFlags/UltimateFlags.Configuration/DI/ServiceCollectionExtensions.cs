using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Config;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.Config;
using UltimateFlags.Configuration.Managers;
using UltimateFlags.Configuration.Repositories;
using UltimateFlags.Configuration.Services;

namespace UltimateFlags.Configuration.DI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUltimateFlags(this IServiceCollection services, IConfiguration configuration)
    {
        services._AddUltimateFlagConfiguration(configuration);

        services.AddScoped<IFlagQueryRepository, FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddScoped<IFlagService, FlagService>();
        services.AddScoped<IFlagCacheService, FlagCacheService>();
        services.AddScoped<IFlagQueryService, FlagQueryService>();
        services.AddScoped<IFlagCommandService, FlagCommandService>();

        return services;
    }

    public static IServiceCollection AddReadOnlyUltimateFlags(this IServiceCollection services, IConfiguration configuration)
    {
        services._AddFlagsComplex(configuration);

        services.AddScoped<IFlagQueryRepository, Repositories.ReadOnly.FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, Repositories.ReadOnly.FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddScoped<IFlagService, FlagService>();
        services.AddScoped<IFlagCacheService, FlagCacheService>();
        services.AddScoped<IFlagQueryService, FlagQueryService>();
        services.AddScoped<IFlagCommandService, FlagCommandService>();

        return services;
    }

    public static IServiceCollection AddSingletonUltimateFlags(this IServiceCollection services, IConfiguration configuration)
    {
        services._AddUltimateFlagConfiguration(configuration);

        services.AddScoped<IFlagQueryRepository, FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddSingleton<IFlagService, Services.Singleton.FlagService>();
        services.AddSingleton<IFlagCacheService, Services.Singleton.FlagCacheService>();
        services.AddSingleton<IFlagQueryService, Services.Singleton.FlagQueryService>();
        services.AddSingleton<IFlagCommandService, Services.Singleton.FlagCommandService>();

        return services;
    }

    public static IServiceCollection AddSingletonReadOnlyUltimateFlags(this IServiceCollection services, IConfiguration configuration)
    {
        services._AddFlagsComplex(configuration);

        services.AddScoped<IFlagQueryRepository, Repositories.ReadOnly.FlagQueryRepository>();
        services.AddScoped<IFlagCommandRepository, Repositories.ReadOnly.FlagCommandRepository>();
        services.AddScoped<IFlagManager, FlagManager>();
        services.AddSingleton<IFlagService, Services.Singleton.FlagService>();
        services.AddSingleton<IFlagCacheService, Services.Singleton.FlagCacheService>();
        services.AddSingleton<IFlagQueryService, Services.Singleton.FlagQueryService>();
        services.AddSingleton<IFlagCommandService, Services.Singleton.FlagCommandService>();

        return services;
    }

    private static IServiceCollection _AddUltimateFlagConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection configurationSection = configuration.GetSection(UltimateFlagConfiguration.SectionName);

        // FlagsComplexProvider is built on first use; checking the flags here makes an invalid configuration fail at
        // registration instead of on the first request. A later invalid reload is logged and the previous flags are kept.
        _ = configurationSection.Get<UltimateFlagConfiguration>()?.Flags.GetFlagsComplex();

        services.Configure<UltimateFlagConfiguration>(configurationSection);
        services.AddSingleton<FlagsComplexProvider>();

        return services;
    }

    private static IServiceCollection _AddFlagsComplex(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection configurationSection = configuration.GetSection(UltimateFlagConfiguration.SectionName);
        UltimateFlagConfiguration? ultimateFlagConfiguration = configurationSection.Get<UltimateFlagConfiguration>();

        return
            services
                .AddSingleton(
                    ultimateFlagConfiguration is not null
                        ? ultimateFlagConfiguration.Flags.GetFlagsComplex()
                        : new FlagsComplex
                        {
                            All = [],
                            ByKey = new Dictionary<string, Flag>(),
                            ById = new Dictionary<Guid, Flag>(),
                            ByName = new Dictionary<(string, Guid?), Flag>(),
                        });
    }
}
