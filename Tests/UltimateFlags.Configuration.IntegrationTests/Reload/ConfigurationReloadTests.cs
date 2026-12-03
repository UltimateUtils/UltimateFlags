using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.Config;
using UltimateFlags.Configuration.DI;

namespace UltimateFlags.Configuration.IntegrationTests.Reload;

[TestFixture]
public class ConfigurationReloadTests
{
    private const string ParentId = "01A1A968-05EA-7445-9702-95FFA353EA91";

    private IConfigurationRoot _configuration = null!;

    [SetUp]
    public void SetUp()
    {
        _configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["UltimateFlags:Flags:0:Id"] = ParentId,
                        ["UltimateFlags:Flags:0:Name"] = "A",
                        ["UltimateFlags:Flags:0:Key"] = "A",
                        ["UltimateFlags:Flags:0:IsOn"] = "true",
                        ["UltimateFlags:Flags:0:CreatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:0:UpdatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:1:Id"] = "01A1A969-721E-713C-B658-1782772551C2",
                        ["UltimateFlags:Flags:1:ParentId"] = ParentId,
                        ["UltimateFlags:Flags:1:Name"] = "B",
                        ["UltimateFlags:Flags:1:Key"] = "A.B",
                        ["UltimateFlags:Flags:1:IsOn"] = "true",
                        ["UltimateFlags:Flags:1:CreatedAt"] = "2026-09-30T03:37:26Z",
                        ["UltimateFlags:Flags:1:UpdatedAt"] = "2026-09-30T03:37:26Z",
                    })
                .Build();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ReloadedConfigurationIsPickedUp(bool singleton)
    {
        using ServiceProvider serviceProvider = _BuildServiceProvider(singleton);

        Assert.That(_IsOn(serviceProvider, "A.B"), Is.True);

        _configuration["UltimateFlags:Flags:0:IsOn"] = "false";
        _configuration.Reload();

        Assert.That(_IsOn(serviceProvider, "A.B"), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FlagsAreNotRebuiltUntilConfigurationIsReloaded(bool singleton)
    {
        using ServiceProvider serviceProvider = _BuildServiceProvider(singleton);
        FlagsComplexProvider flagsComplexProvider = serviceProvider.GetRequiredService<FlagsComplexProvider>();

        FlagsComplex initial = flagsComplexProvider.Current;
        _ = _IsOn(serviceProvider, "A");
        _ = _IsOn(serviceProvider, "A.B");

        Assert.That(flagsComplexProvider.Current, Is.SameAs(initial));

        _configuration.Reload();

        Assert.That(flagsComplexProvider.Current, Is.Not.SameAs(initial));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void InvalidReloadKeepsPreviousFlags(bool singleton)
    {
        using ServiceProvider serviceProvider = _BuildServiceProvider(singleton);

        Assert.That(_IsOn(serviceProvider, "A.B"), Is.True); // flags are loaded on first use

        _configuration["UltimateFlags:Flags:0:IsOn"] = "false";
        _configuration["UltimateFlags:Flags:1:ParentId"] = "00000000-0000-0000-0000-000000000001"; // missing parent
        _configuration.Reload();

        Assert.That(_IsOn(serviceProvider, "A.B"), Is.True);
    }

    private ServiceProvider _BuildServiceProvider(bool singleton)
    {
        ServiceCollection services = new();
        services.AddLogging();

        if (singleton)
            services.AddSingletonUltimateFlags(_configuration);
        else
            services.AddUltimateFlags(_configuration);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private static bool _IsOn(IServiceProvider serviceProvider, string key)
    {
        using IServiceScope serviceScope = serviceProvider.CreateScope();

        return serviceScope.ServiceProvider.GetRequiredService<IFlagService>().IsOn(key);
    }
}
