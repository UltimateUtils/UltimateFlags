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

        services.Configure<UltimateFlagConfiguration>(configurationSection);
        services.AddSingleton<FlagsComplexProvider>();

        // FlagsComplexProvider builds and validates the flags when it is created, which would otherwise be on the first flag read.
        // Making it a dependency of a start-validated option has the host create it on start,
        // so an invalid flag configuration stops the application from starting.
        // UltimateFlagConfiguration itself is not validated: a reload would then throw from IOptionsMonitor,
        // while the provider keeps the previous flags and logs when a reload is invalid.
        services
            .AddOptions<FlagsValidatedOnStart>()
            .Validate<FlagsComplexProvider>((_, _) => true)
            .ValidateOnStart();

        return services;
    }

    // Built and validated at startup in place of the flags themselves; it has no settings of its own.
    private sealed class FlagsValidatedOnStart;

    // The flags are built, and so validated, here while the services are registered:
    // an invalid flag configuration throws OptionsValidationException before the application starts.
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
