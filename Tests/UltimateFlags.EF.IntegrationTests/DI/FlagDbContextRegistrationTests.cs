using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.EF.DI;
using UltimateFlags.EF.Db;
using UltimateFlags.EF.IntegrationTests.Db;

namespace UltimateFlags.EF.IntegrationTests.DI;

[TestFixture]
public class FlagDbContextRegistrationTests
{
    private const string FlagsConnectionString = "Data Source=flags-registration-test.db";

    private const string OtherConnectionString = "Data Source=other-registration-test.db";

    [TestCase(false)]
    [TestCase(true)]
    public void FlagDbContextIsTheSameInstanceAsTheAppContextWithinAScope(bool singleton)
    {
        using ServiceProvider serviceProvider = _BuildServiceProvider(singleton, registerOtherContext: false);
        using IServiceScope scope = serviceProvider.CreateScope();

        FlagDbContext flagDbContext = scope.ServiceProvider.GetRequiredService<FlagDbContext>();
        MyFlagDbContext myFlagDbContext = scope.ServiceProvider.GetRequiredService<MyFlagDbContext>();

        Assert.That(flagDbContext, Is.SameAs(myFlagDbContext));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FlagDbContextKeepsItsOwnOptionsWhenAnotherContextIsRegisteredAfterIt(bool singleton)
    {
        using ServiceProvider serviceProvider = _BuildServiceProvider(singleton, registerOtherContext: true);
        using IServiceScope scope = serviceProvider.CreateScope();

        FlagDbContext flagDbContext = scope.ServiceProvider.GetRequiredService<FlagDbContext>();
        OtherDbContext otherDbContext = scope.ServiceProvider.GetRequiredService<OtherDbContext>();

        Assert.Multiple(
            () =>
            {
                Assert.That(flagDbContext.Database.GetConnectionString(), Is.EqualTo(FlagsConnectionString));
                Assert.That(otherDbContext.Database.GetConnectionString(), Is.EqualTo(OtherConnectionString));
            });
    }

    private static ServiceProvider _BuildServiceProvider(bool singleton, bool registerOtherContext)
    {
        ServiceCollection services = new();
        IConfiguration configuration = new ConfigurationBuilder().Build();

        services.AddLogging();

        if (singleton)
            services.AddSingletonUltimateFlags<MyFlagDbContext>(configuration, options => options.UseSqlite(FlagsConnectionString));
        else
            services.AddUltimateFlags<MyFlagDbContext>(configuration, options => options.UseSqlite(FlagsConnectionString));

        // Registered after the flags context, so the non-generic DbContextOptions now resolve to this context's options.
        if (registerOtherContext)
            services.AddDbContext<OtherDbContext>(options => options.UseSqlite(OtherConnectionString));

        return services.BuildServiceProvider(validateScopes: true);
    }

    private sealed class OtherDbContext : DbContext
    {
        public OtherDbContext(DbContextOptions<OtherDbContext> options) : base(options)
        {
        }
    }
}
