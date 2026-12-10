using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.EF.DI;
using UltimateFlags.EF.IntegrationTests.Db;

namespace UltimateFlags.EF.IntegrationTests.DI;

[TestFixture]
public class CacheTimeLimitTests
{
    private const string FlagKey = "CacheTimeLimitFlag";

    // 0 turns the cache off: a change made behind the library's back shows up on the very next call.
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task ZeroTurnsTheCacheOff(bool singleton, bool isAsync)
    {
        Assert.That(await _IsOnBeforeAndAfterTurningOffDirectlyAsync(singleton, isAsync, cacheTimeLimitInSec: 0), Is.EqualTo((true, false)));
    }

    // Control case: with the cache on, the same direct change stays hidden until the cache entry expires.
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task PositiveValueKeepsTheCacheOn(bool singleton, bool isAsync)
    {
        Assert.That(await _IsOnBeforeAndAfterTurningOffDirectlyAsync(singleton, isAsync, cacheTimeLimitInSec: 60), Is.EqualTo((true, true)));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void NegativeValueIsRejected(bool singleton)
    {
        using SqliteConnection connection = new("Data Source=:memory:");
        using ServiceProvider serviceProvider = _BuildServiceProvider(singleton, cacheTimeLimitInSec: -1, connection);
        using IServiceScope scope = serviceProvider.CreateScope();

        Assert.That(
            () => scope.ServiceProvider.GetRequiredService<IFlagCacheService>(),
            Throws.InstanceOf<OptionsValidationException>());
    }

    private static async Task<(bool Before, bool After)> _IsOnBeforeAndAfterTurningOffDirectlyAsync(
        bool singleton,
        bool isAsync,
        int cacheTimeLimitInSec)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();

        await using ServiceProvider serviceProvider = _BuildServiceProvider(singleton, cacheTimeLimitInSec, connection);
        await _SeedFlagAsync(serviceProvider);

        bool before = await _IsOnAsync(serviceProvider, isAsync);

        await using (AsyncServiceScope scope = serviceProvider.CreateAsyncScope())
        {
            await scope.ServiceProvider
                .GetRequiredService<MyFlagDbContext>()
                .Flags
                .Where(flag => flag.Key == FlagKey)
                .ExecuteUpdateAsync(setters => setters.SetProperty(flag => flag.IsOn, false));
        }

        bool after = await _IsOnAsync(serviceProvider, isAsync);

        return (before, after);
    }

    private static async Task<bool> _IsOnAsync(ServiceProvider serviceProvider, bool isAsync)
    {
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IFlagCacheService flagCacheService = scope.ServiceProvider.GetRequiredService<IFlagCacheService>();

        return
            isAsync
                ? await flagCacheService.IsOnAsync(FlagKey)
                : flagCacheService.IsOn(FlagKey);
    }

    private static async Task _SeedFlagAsync(ServiceProvider serviceProvider)
    {
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        MyFlagDbContext flagDbContext = scope.ServiceProvider.GetRequiredService<MyFlagDbContext>();

        await flagDbContext.Database.EnsureCreatedAsync();

        DateTime utcNow = DateTime.UtcNow;

        flagDbContext.Flags.Add(
            new Flag
            {
                Id = Guid.CreateVersion7(),
                Name = FlagKey,
                Key = FlagKey,
                IsOn = true,
                Description = null,
                ParentId = null,
                CreatedAt = utcNow,
                UpdatedAt = utcNow,
                DeletedAt = null,
            });

        await flagDbContext.SaveChangesAsync();
    }

    private static ServiceProvider _BuildServiceProvider(bool singleton, int cacheTimeLimitInSec, SqliteConnection connection)
    {
        ServiceCollection services = new();

        IConfiguration configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["UltimateFlags:CacheTimeLimitInSec"] = cacheTimeLimitInSec.ToString(),
                    })
                .Build();

        services.AddLogging();

        if (singleton)
            services.AddSingletonUltimateFlags<MyFlagDbContext>(configuration, options => options.UseSqlite(connection));
        else
            services.AddUltimateFlags<MyFlagDbContext>(configuration, options => options.UseSqlite(connection));

        return services.BuildServiceProvider(validateScopes: true);
    }
}
