using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Contracts;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.EF.DI;
using UltimateFlags.EF.IntegrationTests.Db;

namespace UltimateFlags.EF.IntegrationTests.Services;

[TestFixture]
public class FlagNameValidationTests
{
    // An empty name is the important one: a child "x" of an empty-named root would get the KEY "x", the same as a root "x".
    private static readonly string?[] InvalidNames = [null, "", " ", "\t", "a.b", ".", "a b", "a\tb", "a\nb", "a\n"];

    private static IEnumerable<TestCaseData> InvalidNameCases()
    {
        foreach (string? name in InvalidNames)
        foreach (bool singleton in new[] { false, true })
        foreach (bool isAsync in new[] { false, true })
        {
            yield return
                new TestCaseData(name, singleton, isAsync)
                    .SetArgDisplayNames(name is null ? "null" : $"\"{name.Replace("\t", "\\t").Replace("\n", "\\n")}\"", $"singleton={singleton}", $"async={isAsync}");
        }
    }

    [TestCaseSource(nameof(InvalidNameCases))]
    public async Task InvalidNameIsRejected(string? name, bool singleton, bool isAsync)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using ServiceProvider serviceProvider = await _BuildServiceProviderAsync(singleton, connection);

        Exception? thrown = await _CreateAsync(serviceProvider, isAsync, name);
        int flagCount = await _CountFlagsAsync(serviceProvider);

        Assert.Multiple(
            () =>
            {
                Assert.That(thrown, Is.TypeOf<InvalidFlagName>());
                Assert.That(flagCount, Is.Zero);
            });
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task ValidNameIsAccepted(bool singleton, bool isAsync)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        await using ServiceProvider serviceProvider = await _BuildServiceProviderAsync(singleton, connection);

        Exception? thrown = await _CreateAsync(serviceProvider, isAsync, "My-Flag_1");
        int flagCount = await _CountFlagsAsync(serviceProvider);

        Assert.Multiple(
            () =>
            {
                Assert.That(thrown, Is.Null);
                Assert.That(flagCount, Is.EqualTo(1));
            });
    }

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase(" ", false)]
    [TestCase("a.b", false)]
    [TestCase("a\u00A0b", false)]
    [TestCase("a", true)]
    [TestCase("My-Flag_1", true)]
    public void FlagNameRulesIsValid(string? name, bool expected)
    {
        Assert.That(FlagNameRules.IsValid(name), Is.EqualTo(expected));
    }

    private static async Task<Exception?> _CreateAsync(ServiceProvider serviceProvider, bool isAsync, string? name)
    {
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        IFlagCommandService flagCommandService = scope.ServiceProvider.GetRequiredService<IFlagCommandService>();

        FlagCreationRequest creationRequest =
            new()
            {
                Name = name!,
                IsOn = true,
                Description = null,
                ParentId = null,
            };

        try
        {
            if (isAsync)
                _ = await flagCommandService.CreateAsync(creationRequest);
            else
                _ = flagCommandService.Create(creationRequest);

            return null;
        }
        catch (Exception e)
        {
            return e;
        }
    }

    private static async Task<int> _CountFlagsAsync(ServiceProvider serviceProvider)
    {
        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<MyFlagDbContext>().Flags.IgnoreQueryFilters().CountAsync();
    }

    private static async Task<ServiceProvider> _BuildServiceProviderAsync(bool singleton, SqliteConnection connection)
    {
        ServiceCollection services = new();
        IConfiguration configuration = new ConfigurationBuilder().Build();

        services.AddLogging();

        if (singleton)
            services.AddSingletonUltimateFlags<MyFlagDbContext>(configuration, options => options.UseSqlite(connection));
        else
            services.AddUltimateFlags<MyFlagDbContext>(configuration, options => options.UseSqlite(connection));

        ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);

        await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<MyFlagDbContext>().Database.EnsureCreatedAsync();

        return serviceProvider;
    }
}
