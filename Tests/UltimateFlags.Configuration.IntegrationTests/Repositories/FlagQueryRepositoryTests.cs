using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Configuration.DI;
using UltimateFlags.Configuration.Repositories;

namespace UltimateFlags.Configuration.IntegrationTests.Repositories;

// The read-only repository answers every query as the reloading one does.
[TestFixture(false)]
[TestFixture(true)]
public class FlagQueryRepositoryTests
{
    private static readonly Guid IdA = Guid.Parse("01A1A9A0-0000-7000-8000-00000000000A");

    private static readonly Guid IdB = Guid.Parse("01A1A9A0-0000-7000-8000-00000000000B");

    private static readonly Guid IdC = Guid.Parse("01A1A9A0-0000-7000-8000-00000000000C");

    private static readonly Guid IdD = Guid.Parse("01A1A9A0-0000-7000-8000-00000000000D");

    private static readonly Guid IdE = Guid.Parse("01A1A9A0-0000-7000-8000-00000000000E");

    private static readonly Guid IdMissing = Guid.Parse("01A1A9A0-0000-7000-8000-0000000000FF");

    private readonly bool _readOnly;

    private ServiceProvider _serviceProvider = null!;

    private IServiceScope _scope = null!;

    private Func<Guid?, bool?, IQueryable<Flag>> _readAll = null!;

    public FlagQueryRepositoryTests(bool readOnly)
    {
        _readOnly = readOnly;
    }

    [SetUp]
    public void SetUp()
    {
        // A > B > E, A > C (soft-deleted), and D at the root.
        Dictionary<string, string?> settings = new();
        _AddFlag(settings, 0, IdA, null, "A", "A", deleted: false);
        _AddFlag(settings, 1, IdB, IdA, "B", "A.B", deleted: false);
        _AddFlag(settings, 2, IdC, IdA, "C", "A.C", deleted: true);
        _AddFlag(settings, 3, IdD, null, "D", "D", deleted: false);
        _AddFlag(settings, 4, IdE, IdB, "E", "A.B.E", deleted: false);

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        ServiceCollection services = new();
        services.AddLogging();

        if (_readOnly)
            services.AddReadOnlyUltimateFlags(configuration);
        else
            services.AddUltimateFlags(configuration);

        _serviceProvider = services.BuildServiceProvider(validateScopes: true);
        _scope = _serviceProvider.CreateScope();

        // The repository interface is internal; the classes are built the way the registration builds them.
        _readAll =
            _readOnly
                ? ActivatorUtilities.CreateInstance<Configuration.Repositories.ReadOnly.FlagQueryRepository>(_scope.ServiceProvider).ReadAll
                : ActivatorUtilities.CreateInstance<FlagQueryRepository>(_scope.ServiceProvider).ReadAll;
    }

    [TearDown]
    public void TearDown()
    {
        _scope.Dispose();
        _serviceProvider.Dispose();
    }

    private static IEnumerable<TestCaseData> ReadAllCases()
    {
        yield return new TestCaseData(null, (bool?)false, new[] { IdA, IdD }).SetName("Roots, not deleted");
        yield return new TestCaseData(null, null, new[] { IdA, IdD }).SetName("Roots, any");
        yield return new TestCaseData(null, (bool?)true, Array.Empty<Guid>()).SetName("Roots, deleted");
        yield return new TestCaseData((Guid?)IdA, (bool?)false, new[] { IdB }).SetName("Children of A, not deleted");
        yield return new TestCaseData((Guid?)IdA, (bool?)true, new[] { IdC }).SetName("Children of A, deleted");
        yield return new TestCaseData((Guid?)IdA, null, new[] { IdB, IdC }).SetName("Children of A, any");
        yield return new TestCaseData((Guid?)IdB, (bool?)false, new[] { IdE }).SetName("Children of B");
        yield return new TestCaseData((Guid?)IdE, null, Array.Empty<Guid>()).SetName("Children of a leaf");
        yield return new TestCaseData((Guid?)IdMissing, null, Array.Empty<Guid>()).SetName("Children of a missing flag");
    }

    [TestCaseSource(nameof(ReadAllCases))]
    public void ReadAllReturnsOnlyTheChildrenOfTheParent(Guid? parentId, bool? deleted, Guid[] expectedIds)
    {
        Guid[] ids = _readAll(parentId, deleted).Select(flag => flag.Id).ToArray();

        Assert.That(ids, Is.EquivalentTo(expectedIds));
    }

    private static void _AddFlag(
        Dictionary<string, string?> settings,
        int index,
        Guid id,
        Guid? parentId,
        string name,
        string key,
        bool deleted)
    {
        string prefix = $"UltimateFlags:Flags:{index}:";

        settings[prefix + nameof(Flag.Id)] = id.ToString();
        settings[prefix + nameof(Flag.ParentId)] = parentId?.ToString();
        settings[prefix + nameof(Flag.Name)] = name;
        settings[prefix + nameof(Flag.Key)] = key;
        settings[prefix + nameof(Flag.IsOn)] = "true";
        settings[prefix + nameof(Flag.CreatedAt)] = "2026-09-30T03:37:26Z";
        settings[prefix + nameof(Flag.UpdatedAt)] = "2026-09-30T03:37:26Z";
        settings[prefix + nameof(Flag.DeletedAt)] = deleted ? "2026-10-07T14:25:27Z" : null;
    }
}
