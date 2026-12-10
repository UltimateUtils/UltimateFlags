using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.DI;
using UltimatePagination.Abstraction;

namespace UltimateFlags.Configuration.IntegrationTests.Services;

// List and GetAllDeleted, sync and async, accept the same page numbers and sizes.
[TestFixture]
public class PaginationValidationTests
{
    public enum Query
    {
        List,
        GetAllDeleted,
    }

    public enum Registration
    {
        Scoped,
        ReadOnly,
        Singleton,
        SingletonReadOnly,
    }

    private static readonly (int PageNumber, int PageSize, bool Valid)[] Pages =
    [
        (0, 20, false),
        (-1, 20, false),
        (1, 0, false),
        (1, -1, false),
        (1, PaginationRules.MaxPageSize + 1, false),
        (1, int.MaxValue, false),
        (1, 1, true),
        (1, PaginationRules.MaxPageSize, true),
        (2, 20, true),
    ];

    private static IEnumerable<TestCaseData> Cases()
    {
        foreach ((int pageNumber, int pageSize, bool valid) in Pages)
        foreach (Query query in Enum.GetValues<Query>())
        foreach (Registration registration in Enum.GetValues<Registration>())
        foreach (bool isAsync in new[] { false, true })
        {
            yield return new TestCaseData(query, registration, isAsync, pageNumber, pageSize, valid);
        }
    }

    [TestCaseSource(nameof(Cases))]
    public async Task PageIsValidatedAsync(
        Query query,
        Registration registration,
        bool isAsync,
        int pageNumber,
        int pageSize,
        bool valid)
    {
        IConfiguration configuration = new ConfigurationBuilder().Build();
        ServiceCollection services = new();
        services.AddLogging();

        _ =
            registration switch
            {
                Registration.Scoped => services.AddUltimateFlags(configuration),
                Registration.ReadOnly => services.AddReadOnlyUltimateFlags(configuration),
                Registration.Singleton => services.AddSingletonUltimateFlags(configuration),
                Registration.SingletonReadOnly => services.AddSingletonReadOnlyUltimateFlags(configuration),
                _ => throw new ArgumentOutOfRangeException(nameof(registration)),
            };

        await using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IFlagQueryService flagQueryService = scope.ServiceProvider.GetRequiredService<IFlagQueryService>();

        Exception? thrown = null;

        try
        {
            IPagedList<FlagResponse> _ =
                (query, isAsync) switch
                {
                    (Query.List, false) => flagQueryService.List(pageNumber: pageNumber, pageSize: pageSize),
                    (Query.List, true) => await flagQueryService.ListAsync(pageNumber: pageNumber, pageSize: pageSize),
                    (Query.GetAllDeleted, false) => flagQueryService.GetAllDeleted(pageNumber, pageSize),
                    (Query.GetAllDeleted, true) => await flagQueryService.GetAllDeletedAsync(pageNumber, pageSize),
                    _ => throw new ArgumentOutOfRangeException(nameof(query)),
                };
        }
        catch (Exception e)
        {
            thrown = e;
        }

        if (valid)
            Assert.That(thrown, Is.Null);
        else
            Assert.That(thrown, Is.TypeOf<InvalidPaginationInfo>().With.Message.EqualTo(PaginationRules.ErrorMessage));
    }
}
