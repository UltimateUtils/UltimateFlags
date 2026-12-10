using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.Configuration.DI;

namespace UltimateFlags.Configuration.IntegrationTests.Config;

[TestFixture]
public class FlagsConfigurationValidationTests
{
    private const string IdA = "01A1A968-05EA-7445-9702-95FFA353EA91";

    private const string IdB = "01A1A969-721E-713C-B658-1782772551C2";

    private const string IdC = "01A1A96A-8CE3-727B-8E5A-83A132AD39AA";

    public enum Registration
    {
        Scoped,
        ReadOnly,
        Singleton,
        SingletonReadOnly,
    }

    public sealed record FlagConfig(string? Id, string? ParentId, string? Name, string? Key);

    private static IEnumerable<(string Name, FlagConfig[] Flags, string ExpectedMessagePart)> InvalidCases()
    {
        yield return (
            "KeyMismatch",
            [new(IdA, null, "A", "A"), new(IdB, IdA, "B", "B")],
            "Key is 'B', but its name and its ancestors' names make 'A.B'");

        yield return (
            "KeyMismatchDeep",
            [new(IdA, null, "A", "A"), new(IdB, IdA, "B", "A.B"), new(IdC, IdB, "C", "A.X.C")],
            "Key is 'A.X.C', but its name and its ancestors' names make 'A.B.C'");

        yield return (
            "KeyMissing",
            [new(IdA, null, "A", "A"), new(IdB, IdA, "B", null)],
            "Key is missing; it must be 'A.B'");

        yield return (
            "ParentMissing",
            [new(IdA, null, "A", "A"), new(IdB, IdC, "B", "A.B")],
            $"ParentId {Guid.Parse(IdC)} does not match the Id of any flag");

        yield return (
            "IdMissing",
            [new(null, null, "A", "A")],
            "Flags[0] ('A'): Id is missing");

        yield return (
            "IdDuplicate",
            [new(IdA, null, "A", "A"), new(IdA, null, "B", "B")],
            $"Id {Guid.Parse(IdA)} is used by more than one flag");

        yield return (
            "NameEmpty",
            [new(IdA, null, "", "")],
            "Flag name must not be empty");

        yield return (
            "NameWithDot",
            [new(IdA, null, "A.B", "A.B")],
            "may not have the following characters");

        yield return (
            "KeyDuplicate",
            [new(IdA, null, "A", "A"), new(IdB, null, "A", "A")],
            "Key 'A' is used by more than one flag");

        yield return (
            "NameDuplicateUnderSameParent",
            [new(IdA, null, "A", "A"), new(IdB, null, "A", "A")],
            "Name 'A' is used by more than one flag under the same parent (root)");

        yield return (
            "ParentLoop",
            [new(IdA, IdB, "A", "B.A"), new(IdB, IdA, "B", "A.B")],
            "loops back to a flag already visited");
    }

    private static IEnumerable<TestCaseData> InvalidCasesForEveryRegistration()
    {
        foreach ((string name, FlagConfig[] flags, string expectedMessagePart) in InvalidCases())
        foreach (Registration registration in Enum.GetValues<Registration>())
        {
            yield return
                new TestCaseData(flags, expectedMessagePart, registration)
                    .SetArgDisplayNames(name, registration.ToString());
        }
    }

    [TestCaseSource(nameof(InvalidCasesForEveryRegistration))]
    public void InvalidConfigurationFailsAtRegistration(FlagConfig[] flags, string expectedMessagePart, Registration registration)
    {
        IConfiguration configuration = _BuildConfiguration(flags);

        Assert.That(
            () => _Register(new ServiceCollection(), configuration, registration),
            Throws.InvalidOperationException.With.Message.Contains(expectedMessagePart));
    }

    [Test]
    public void EveryProblemIsReportedAtOnce()
    {
        IConfiguration configuration = _BuildConfiguration([new(null, null, "A", "A"), new(IdB, IdC, "", "")]);

        Assert.That(
            () => _Register(new ServiceCollection(), configuration, Registration.Scoped),
            Throws.InvalidOperationException
                .With.Message.Contains("Id is missing")
                .And.Message.Contains("Flag name must not be empty")
                .And.Message.Contains("does not match the Id of any flag"));
    }

    [TestCase(Registration.Scoped)]
    [TestCase(Registration.ReadOnly)]
    [TestCase(Registration.Singleton)]
    [TestCase(Registration.SingletonReadOnly)]
    public void ValidConfigurationIsAccepted(Registration registration)
    {
        IConfiguration configuration =
            _BuildConfiguration([new(IdA, null, "A", "A"), new(IdB, IdA, "B", "A.B"), new(IdC, IdB, "C", "A.B.C")]);

        ServiceCollection services = new();
        services.AddLogging();
        _Register(services, configuration, registration);

        using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);
        using IServiceScope scope = serviceProvider.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IFlagService>().IsOn("A.B.C"), Is.True);
    }

    // A reload whose KEYs do not match the hierarchy is rejected like any other invalid reload: the previous flags stay.
    [TestCase(Registration.Scoped)]
    [TestCase(Registration.Singleton)]
    public void ReloadWithMismatchedKeyKeepsPreviousFlags(Registration registration)
    {
        IConfigurationRoot configuration = _BuildConfiguration([new(IdA, null, "A", "A"), new(IdB, IdA, "B", "A.B")]);

        ServiceCollection services = new();
        services.AddLogging();
        _Register(services, configuration, registration);

        using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);

        Assert.That(_IsOn(serviceProvider, "A.B"), Is.True);

        configuration["UltimateFlags:Flags:1:Key"] = "B";
        configuration.Reload();

        Assert.Multiple(
            () =>
            {
                Assert.That(_IsOn(serviceProvider, "A.B"), Is.True);
                Assert.That(_IsOn(serviceProvider, "B"), Is.False);
            });
    }

    private static bool _IsOn(ServiceProvider serviceProvider, string key)
    {
        using IServiceScope scope = serviceProvider.CreateScope();

        return scope.ServiceProvider.GetRequiredService<IFlagService>().IsOn(key);
    }

    private static void _Register(IServiceCollection services, IConfiguration configuration, Registration registration)
    {
        _ =
            registration switch
            {
                Registration.Scoped => services.AddUltimateFlags(configuration),
                Registration.ReadOnly => services.AddReadOnlyUltimateFlags(configuration),
                Registration.Singleton => services.AddSingletonUltimateFlags(configuration),
                Registration.SingletonReadOnly => services.AddSingletonReadOnlyUltimateFlags(configuration),
                _ => throw new ArgumentOutOfRangeException(nameof(registration)),
            };
    }

    private static IConfigurationRoot _BuildConfiguration(FlagConfig[] flags)
    {
        Dictionary<string, string?> values = new();

        for (int i = 0; i < flags.Length; i++)
        {
            string prefix = $"UltimateFlags:Flags:{i}:";

            values[$"{prefix}Id"] = flags[i].Id;
            values[$"{prefix}ParentId"] = flags[i].ParentId;
            values[$"{prefix}Name"] = flags[i].Name;
            values[$"{prefix}Key"] = flags[i].Key;
            values[$"{prefix}IsOn"] = "true";
            values[$"{prefix}CreatedAt"] = "2026-09-30T03:37:26Z";
            values[$"{prefix}UpdatedAt"] = "2026-09-30T03:37:26Z";
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
