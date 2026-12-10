using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.DI;

namespace UltimateFlags.Configuration.IntegrationTests.Services;

// The configuration backend's async methods give the same results as the sync ones, as completed tasks.
[TestFixture(Registration.Scoped)]
[TestFixture(Registration.ReadOnly)]
[TestFixture(Registration.Singleton)]
[TestFixture(Registration.SingletonReadOnly)]
public class AsyncMethodsTests
{
    private static readonly Guid IdA = Guid.Parse("01A1A968-05EA-7445-9702-95FFA353EA91");

    private static readonly Guid IdB = Guid.Parse("01A1A969-721E-713C-B658-1782772551C2");

    private static readonly Guid IdC = Guid.Parse("01A1A96A-8CE3-727B-8E5A-83A132AD39AA");

    private static readonly Guid IdMissing = Guid.Parse("01A1A9FF-0000-7000-8000-000000000001");

    private readonly Registration _registration;

    private ServiceProvider _serviceProvider = null!;

    private IServiceScope _scope = null!;

    public AsyncMethodsTests(Registration registration)
    {
        _registration = registration;
    }

    public enum Registration
    {
        Scoped,
        ReadOnly,
        Singleton,
        SingletonReadOnly,
    }

    private IFlagService FlagService => _scope.ServiceProvider.GetRequiredService<IFlagService>();

    private IFlagCacheService FlagCacheService => _scope.ServiceProvider.GetRequiredService<IFlagCacheService>();

    private IFlagQueryService FlagQueryService => _scope.ServiceProvider.GetRequiredService<IFlagQueryService>();

    private IFlagCommandService FlagCommandService => _scope.ServiceProvider.GetRequiredService<IFlagCommandService>();

    [SetUp]
    public void SetUp()
    {
        // A (on) > B (off), and C (on) soft-deleted under A.
        IConfiguration configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["UltimateFlags:Flags:0:Id"] = IdA.ToString(),
                        ["UltimateFlags:Flags:0:Name"] = "A",
                        ["UltimateFlags:Flags:0:Key"] = "A",
                        ["UltimateFlags:Flags:0:IsOn"] = "true",
                        ["UltimateFlags:Flags:0:CreatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:0:UpdatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:1:Id"] = IdB.ToString(),
                        ["UltimateFlags:Flags:1:ParentId"] = IdA.ToString(),
                        ["UltimateFlags:Flags:1:Name"] = "B",
                        ["UltimateFlags:Flags:1:Key"] = "A.B",
                        ["UltimateFlags:Flags:1:IsOn"] = "false",
                        ["UltimateFlags:Flags:1:CreatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:1:UpdatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:2:Id"] = IdC.ToString(),
                        ["UltimateFlags:Flags:2:ParentId"] = IdA.ToString(),
                        ["UltimateFlags:Flags:2:Name"] = "C",
                        ["UltimateFlags:Flags:2:Key"] = "A.C",
                        ["UltimateFlags:Flags:2:IsOn"] = "true",
                        ["UltimateFlags:Flags:2:CreatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:2:UpdatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:2:DeletedAt"] = "2026-10-07T14:25:27Z",
                    })
                .Build();

        ServiceCollection services = new();
        services.AddLogging();

        _ =
            _registration switch
            {
                Registration.Scoped => services.AddUltimateFlags(configuration),
                Registration.ReadOnly => services.AddReadOnlyUltimateFlags(configuration),
                Registration.Singleton => services.AddSingletonUltimateFlags(configuration),
                Registration.SingletonReadOnly => services.AddSingletonReadOnlyUltimateFlags(configuration),
                _ => throw new ArgumentOutOfRangeException(),
            };

        _serviceProvider = services.BuildServiceProvider(validateScopes: true);
        _scope = _serviceProvider.CreateScope();
    }

    [TearDown]
    public void TearDown()
    {
        _scope.Dispose();
        _serviceProvider.Dispose();
    }

    [TestCase("A")]
    [TestCase("A.B")]
    [TestCase("A.C")]
    [TestCase("Missing")]
    public async Task IsOnAsyncMatchesIsOn(string key)
    {
        bool expected = FlagService.IsOn(key);

        Assert.Multiple(
            () =>
            {
                Assert.That(FlagService.IsOnAsync(key).Result, Is.EqualTo(expected));
                Assert.That(FlagCacheService.IsOnAsync(key).Result, Is.EqualTo(expected));
            });

        Assert.That(await FlagService.IsOnAsync(key), Is.EqualTo(key == "A"));
    }

    [Test]
    public async Task GetAsyncMatchesGet()
    {
        (FlagResponse? Async, FlagResponse? Sync)[] pairs =
        [
            (await FlagQueryService.GetAsync(IdB), FlagQueryService.Get(IdB)),
            (await FlagQueryService.GetAsync("A.B"), FlagQueryService.Get("A.B")),
            (await FlagQueryService.GetAsync("B", IdA), FlagQueryService.Get("B", IdA)),
            (await FlagQueryService.GetRequiredAsync(IdB), FlagQueryService.GetRequired(IdB)),
            (await FlagQueryService.GetRequiredAsync("A.B"), FlagQueryService.GetRequired("A.B")),
            (await FlagQueryService.GetRequiredAsync("B", IdA), FlagQueryService.GetRequired("B", IdA)),
        ];

        FlagResponse? missing = await FlagQueryService.GetAsync(IdMissing);

        Assert.Multiple(
            () =>
            {
                foreach ((FlagResponse? async, FlagResponse? sync) in pairs)
                {
                    Assert.That(async, Is.Not.Null);
                    Assert.That(async, Is.EqualTo(sync));
                }

                Assert.That(missing, Is.Null);
            });
    }

    [Test]
    public async Task ListAsyncAndGetAllDeletedAsyncMatchSync()
    {
        Guid[] listed = [.. (await FlagQueryService.ListAsync(pageSize: 10)).Select(flag => flag.Id)];
        Guid[] deleted = [.. (await FlagQueryService.GetAllDeletedAsync(pageSize: 10)).Select(flag => flag.Id)];

        Assert.Multiple(
            () =>
            {
                Assert.That(listed, Is.EqualTo(FlagQueryService.List(pageSize: 10).Select(flag => flag.Id)));
                Assert.That(listed, Is.EqualTo(new[] { IdA, IdB }));
                Assert.That(deleted, Is.EqualTo(FlagQueryService.GetAllDeleted(pageSize: 10).Select(flag => flag.Id)));
                Assert.That(deleted, Is.EqualTo(new[] { IdC }));
            });
    }

    // A failure comes back as a faulted task, not as an exception thrown at the call.
    [Test]
    public void FailuresAreReturnedAsFaultedTasks()
    {
        Task<FlagResponse> notFound = FlagQueryService.GetRequiredAsync(IdMissing);
        Task<UltimatePagination.Abstraction.IPagedList<FlagResponse>> invalidPage = FlagQueryService.ListAsync(pageNumber: 0);

        Assert.Multiple(
            () =>
            {
                Assert.That(notFound.IsFaulted, Is.True);
                Assert.ThrowsAsync<FlagNotFound>(() => notFound);
                Assert.That(invalidPage.IsFaulted, Is.True);
                Assert.ThrowsAsync<InvalidPaginationInfo>(() => invalidPage);
            });
    }

    [Test]
    public void CanceledTokenGivesCanceledTasks()
    {
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();
        CancellationToken canceled = cancellationTokenSource.Token;

        Assert.Multiple(
            () =>
            {
                Assert.That(FlagService.IsOnAsync("A", canceled).IsCanceled, Is.True);
                Assert.That(FlagCacheService.IsOnAsync("A", canceled).IsCanceled, Is.True);
                Assert.That(FlagQueryService.GetAsync(IdA, canceled).IsCanceled, Is.True);
                Assert.That(FlagQueryService.ListAsync(cancellationToken: canceled).IsCanceled, Is.True);
            });
    }

    [Test]
    public void EvictAndClearDoNothing()
    {
        Assert.Multiple(
            () =>
            {
                Assert.That(() => FlagCacheService.Evict("A"), Throws.Nothing);
                Assert.That(() => FlagCacheService.Clear(), Throws.Nothing);
                Assert.That(FlagCacheService.IsOn("A"), Is.True);
            });
    }

    [Test]
    public void CommandsAreStillNotSupported()
    {
        Assert.Multiple(
            () =>
            {
                Assert.That(() => FlagCommandService.EnableAsync(IdA), Throws.TypeOf<NotSupported>());
                Assert.That(() => FlagCommandService.Enable(IdA), Throws.TypeOf<NotSupported>());
            });
    }
}
