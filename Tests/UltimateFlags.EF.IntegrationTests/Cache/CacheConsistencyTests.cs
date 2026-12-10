using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.EF.DI;
using UltimateFlags.EF.IntegrationTests.Db;
using UltimateFlags.Utils;

namespace UltimateFlags.EF.IntegrationTests.Cache;

[TestFixture]
public class CacheConsistencyTests
{
    private const string FlagKey = "CacheConsistencyFlag";

    private static readonly Guid FlagId = Guid.Parse("01A1A9FE-0000-7000-8000-000000000001");

    private string _dbPath = null!;

    [SetUp]
    public void SetUp()
    {
        _dbPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"cache-consistency-{Guid.NewGuid():N}.db");
    }

    [TearDown]
    public void TearDown()
    {
        SqliteConnection.ClearAllPools();

        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    // A write that clears the cache while an IsOn read is in flight must keep that read's (possibly old) result out of
    // the cache. The interceptor clears the cache right after the IsOn query has run, as a concurrent write would.
    [TestCase(false, false, true)]
    [TestCase(false, true, true)]
    [TestCase(true, false, true)]
    [TestCase(true, true, true)]
    [TestCase(false, false, false)] // control: no invalidation during the read, so the result is cached
    [TestCase(true, true, false)]
    public async Task ResultReadAcrossAnInvalidationIsNotCached(bool singleton, bool isAsync, bool invalidateDuringRead)
    {
        InvalidateDuringReadInterceptor interceptor = new();

        await using ServiceProvider serviceProvider = await _BuildServiceProviderAsync(singleton, interceptor);
        FlagCache flagCache = serviceProvider.GetRequiredService<FlagCache>();
        interceptor.FlagCache = flagCache;

        interceptor.Armed = invalidateDuringRead;
        bool isOn = await _IsOnAsync(serviceProvider, isAsync);
        interceptor.Armed = false;

        Assert.Multiple(
            () =>
            {
                Assert.That(isOn, Is.True);
                Assert.That(flagCache.Cache.TryGetValue(FlagKey, out _), Is.EqualTo(!invalidateDuringRead));
            });
    }

    // A flag turned off inside an application transaction: before the commit another request reads the committed
    // value (on) and caches it; after the commit the cache must not keep serving it.
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task WriteInsideTransactionIsVisibleAfterCommit(bool throughSaveChanges, bool asyncCommit)
    {
        await using ServiceProvider serviceProvider = await _BuildServiceProviderAsync(singleton: false, interceptor: null);

        await using (AsyncServiceScope writeScope = serviceProvider.CreateAsyncScope())
        {
            MyFlagDbContext flagDbContext = writeScope.ServiceProvider.GetRequiredService<MyFlagDbContext>();
            IFlagCommandService flagCommandService = writeScope.ServiceProvider.GetRequiredService<IFlagCommandService>();

            await using IDbContextTransaction transaction = await flagDbContext.Database.BeginTransactionAsync();

            if (throughSaveChanges)
                _ = flagCommandService.Update(FlagId, new FlagUpdateRequest { IsOn = false });
            else
                flagCommandService.Disable(FlagKey);

            Assert.That(await _IsOnAsync(serviceProvider, isAsync: false), Is.True, "another request still sees the committed value before the commit");

            if (asyncCommit)
                await transaction.CommitAsync();
            else
                transaction.Commit();
        }

        Assert.That(await _IsOnAsync(serviceProvider, isAsync: false), Is.False);
    }

    [Test]
    public async Task WriteInsideRolledBackTransactionLeavesTheFlagAsItWas()
    {
        await using ServiceProvider serviceProvider = await _BuildServiceProviderAsync(singleton: false, interceptor: null);

        await using (AsyncServiceScope writeScope = serviceProvider.CreateAsyncScope())
        {
            MyFlagDbContext flagDbContext = writeScope.ServiceProvider.GetRequiredService<MyFlagDbContext>();
            IFlagCommandService flagCommandService = writeScope.ServiceProvider.GetRequiredService<IFlagCommandService>();

            await using IDbContextTransaction transaction = await flagDbContext.Database.BeginTransactionAsync();

            flagCommandService.Disable(FlagKey);
            _ = await _IsOnAsync(serviceProvider, isAsync: false);

            await transaction.RollbackAsync();
        }

        Assert.That(await _IsOnAsync(serviceProvider, isAsync: false), Is.True);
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

    // A file DB, so the reading and the writing scopes use separate connections, as separate requests would.
    private async Task<ServiceProvider> _BuildServiceProviderAsync(bool singleton, IInterceptor? interceptor)
    {
        ServiceCollection services = new();
        IConfiguration configuration = new ConfigurationBuilder().Build();
        string connectionString = $"Data Source={_dbPath}";

        services.AddLogging();

        Action<DbContextOptionsBuilder> optionsAction =
            options =>
            {
                options.UseSqlite(connectionString);

                if (interceptor is not null)
                    options.AddInterceptors(interceptor);
            };

        if (singleton)
            services.AddSingletonUltimateFlags<MyFlagDbContext>(configuration, optionsAction);
        else
            services.AddUltimateFlags<MyFlagDbContext>(configuration, optionsAction);

        ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        MyFlagDbContext flagDbContext = scope.ServiceProvider.GetRequiredService<MyFlagDbContext>();

        await flagDbContext.Database.EnsureCreatedAsync();

        DateTime utcNow = DateTime.UtcNow;

        flagDbContext.Flags.Add(
            new Flag
            {
                Id = FlagId,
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

        return serviceProvider;
    }

    private sealed class InvalidateDuringReadInterceptor : DbCommandInterceptor
    {
        public FlagCache? FlagCache { get; set; }

        public bool Armed { get; set; }

        public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
        {
            _InvalidateIfArmed();

            return result;
        }

        public override ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            _InvalidateIfArmed();

            return ValueTask.FromResult(result);
        }

        private void _InvalidateIfArmed()
        {
            if (Armed)
                FlagCache!.Invalidate();
        }
    }
}
