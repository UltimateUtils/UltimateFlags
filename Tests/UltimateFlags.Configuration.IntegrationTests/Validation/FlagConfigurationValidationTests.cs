using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UltimateFlags.Configuration.DI;

namespace UltimateFlags.Configuration.IntegrationTests.Validation;

[TestFixture]
public class FlagConfigurationValidationTests
{
    private const string RootId = "01A1A968-05EA-7445-9702-95FFA353EA91";

    private const string ChildId = "01A1A969-721E-713C-B658-1782772551C2";

    private const string GrandchildId = "01A1A969-9C22-77AF-9C71-14455B6B3F66";

    private const string MissingId = "00000000-0000-0000-0000-000000000001";

    public enum Registration
    {
        Scoped,
        Singleton,
        ReadOnly,
        SingletonReadOnly,
    }

    private static readonly Registration[] _registrations = Enum.GetValues<Registration>();

    [TestCaseSource(nameof(_registrations))]
    public void ValidFlagsPassStartupValidation(Registration registration)
    {
        Dictionary<string, string?> settings = _ValidSettings();

        Assert.That(() => _StartUp(settings, registration), Throws.Nothing);
    }

    [TestCaseSource(nameof(_registrations))]
    public void NoFlagsPassStartupValidation(Registration registration)
    {
        Assert.That(() => _StartUp([], registration), Throws.Nothing);
    }

    [TestCaseSource(nameof(_registrations))]
    public void InvalidFlagsFailStartupValidation(Registration registration)
    {
        Dictionary<string, string?> settings = _ValidSettings();
        settings["UltimateFlags:Flags:1:Key"] = "A.X";

        OptionsValidationException? exception = _StartUpAndCatch(settings, registration);

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Failures, Has.Some.Contains("Key must be 'A.B'"));
    }

    [Test]
    public void InvalidFlagsFailBeforeAnyFlagIsRead()
    {
        Dictionary<string, string?> settings = _ValidSettings();
        settings["UltimateFlags:Flags:1:Key"] = "A.X";

        using ServiceProvider serviceProvider = _BuildServiceProvider(settings, Registration.Scoped);

        // What the host runs when it starts, before any request.
        Assert.That(
            () => serviceProvider.GetRequiredService<IStartupValidator>().Validate(),
            Throws.InstanceOf<OptionsValidationException>());
    }

    [TestCase("UltimateFlags:Flags:1:ParentId", MissingId, $"ParentId {MissingId} does not match the Id of any flag")]
    [TestCase("UltimateFlags:Flags:1:Key", "B", "Key must be 'A.B'")]
    [TestCase("UltimateFlags:Flags:0:Key", "AA", "Key must be 'A'")]
    [TestCase("UltimateFlags:Flags:1:Name", "B.C", "may not have the following characters")]
    [TestCase("UltimateFlags:Flags:1:Name", "B C", "may not have the following characters")]
    [TestCase("UltimateFlags:Flags:1:Name", "", "must not be empty")]
    [TestCase("UltimateFlags:Flags:1:Key", "", "Key is missing")]
    // Guid.ToString() writes lower case.
    [TestCase("UltimateFlags:Flags:1:Id", RootId, "Id '01a1a968-05ea-7445-9702-95ffa353ea91' is used by more than one flag: Flags[0], Flags[1]")]
    [TestCase("UltimateFlags:Flags:0:Id", "00000000-0000-0000-0000-000000000000", "Id is missing")]
    [TestCase("UltimateFlags:Flags:0:ParentId", GrandchildId, "the chain of ParentIds loops back on itself")]
    [TestCase("UltimateFlags:Flags:0:ParentId", RootId, "the chain of ParentIds loops back on itself")]
    public void EachProblemIsReported(string setting, string value, string expectedFailure)
    {
        Dictionary<string, string?> settings = _ValidSettings();
        settings[setting] = value;

        OptionsValidationException? exception = _StartUpAndCatch(settings, Registration.Scoped);

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Failures, Has.Some.Contains(expectedFailure));
    }

    [Test]
    public void DuplicateKeysAreReported()
    {
        Dictionary<string, string?> settings = _ValidSettings();
        _AddFlag(settings, 3, "01A1A96A-0000-7000-8000-000000000003", parentId: RootId, name: "B", key: "A.B");

        OptionsValidationException? exception = _StartUpAndCatch(settings, Registration.Scoped);

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Failures, Has.Some.Contains("Key 'A.B' is used by more than one flag: Flags[1], Flags[3]"));
    }

    [Test]
    public void AWrongKeyOfAParentIsReportedOnlyOnTheParent()
    {
        Dictionary<string, string?> settings = _ValidSettings();
        settings["UltimateFlags:Flags:1:Key"] = "X";

        OptionsValidationException? exception = _StartUpAndCatch(settings, Registration.Scoped);

        // The grandchild's Key, A.B.C, is right: expected Keys come from the Names, not from the parent's Key.
        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Failures, Has.Exactly(1).Items);
        Assert.That(exception.Failures.Single(), Does.StartWith("Flags[1] "));
    }

    // Only the first live flag under the deleted one is reported: below it, every live flag has a live parent.
    [TestCase(new[] { 0 }, 1, "it is not deleted but its parent, 'A', is")]
    [TestCase(new[] { 1 }, 2, "it is not deleted but its parent, 'A.B', is")]
    [TestCase(new[] { 0, 1 }, 2, "it is not deleted but its parent, 'A.B', is")]
    public void ALiveFlagUnderADeletedParentIsReportedOnce(int[] deletedIndexes, int reportedIndex, string expectedFailure)
    {
        Dictionary<string, string?> settings = _ValidSettings();

        foreach (int index in deletedIndexes)
        {
            settings[$"UltimateFlags:Flags:{index}:DeletedAt"] = "2026-10-07T14:25:27Z";
        }

        OptionsValidationException? exception = _StartUpAndCatch(settings, Registration.Scoped);

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Failures, Has.Exactly(1).Items);
        Assert.That(exception.Failures.Single(), Does.StartWith($"Flags[{reportedIndex}] ").And.Contains(expectedFailure));
    }

    // Deleting a flag deletes its descendants, so a deleted flag may have live ancestors but no live descendants.
    [TestCase(new[] { 0, 1, 2 })]
    [TestCase(new[] { 1, 2 })]
    [TestCase(new[] { 2 })]
    public void DeletedSubtreesPassStartupValidation(int[] deletedIndexes)
    {
        Dictionary<string, string?> settings = _ValidSettings();

        foreach (int index in deletedIndexes)
        {
            settings[$"UltimateFlags:Flags:{index}:DeletedAt"] = "2026-10-07T14:25:27Z";
        }

        Assert.That(() => _StartUp(settings, Registration.Scoped), Throws.Nothing);
    }

    [Test]
    public void AllProblemsAreReportedTogether()
    {
        Dictionary<string, string?> settings = _ValidSettings();
        settings["UltimateFlags:Flags:1:Name"] = "B.";
        settings["UltimateFlags:Flags:2:ParentId"] = MissingId;

        OptionsValidationException? exception = _StartUpAndCatch(settings, Registration.Scoped);

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.Failures, Has.Exactly(2).Items);
    }

    private static OptionsValidationException? _StartUpAndCatch(Dictionary<string, string?> settings, Registration registration)
    {
        try
        {
            _StartUp(settings, registration);
            return null;
        }
        catch (OptionsValidationException e)
        {
            return e;
        }
    }

    // Registers the services and runs the startup validation, as the host does when it starts.
    private static void _StartUp(Dictionary<string, string?> settings, Registration registration)
    {
        using ServiceProvider serviceProvider = _BuildServiceProvider(settings, registration);

        serviceProvider.GetService<IStartupValidator>()?.Validate();
    }

    private static ServiceProvider _BuildServiceProvider(Dictionary<string, string?> settings, Registration registration)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        ServiceCollection services = new();
        services.AddLogging();

        _ = registration switch
        {
            Registration.Scoped => services.AddUltimateFlags(configuration),
            Registration.Singleton => services.AddSingletonUltimateFlags(configuration),
            Registration.ReadOnly => services.AddReadOnlyUltimateFlags(configuration),
            Registration.SingletonReadOnly => services.AddSingletonReadOnlyUltimateFlags(configuration),
            _ => throw new ArgumentOutOfRangeException(nameof(registration)),
        };

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    // A -> A.B -> A.B.C
    private static Dictionary<string, string?> _ValidSettings()
    {
        Dictionary<string, string?> settings = new();

        _AddFlag(settings, 0, RootId, parentId: null, name: "A", key: "A");
        _AddFlag(settings, 1, ChildId, parentId: RootId, name: "B", key: "A.B");
        _AddFlag(settings, 2, GrandchildId, parentId: ChildId, name: "C", key: "A.B.C");

        return settings;
    }

    private static void _AddFlag(
        Dictionary<string, string?> settings,
        int index,
        string id,
        string? parentId,
        string name,
        string key)
    {
        string prefix = $"UltimateFlags:Flags:{index}";

        settings[$"{prefix}:Id"] = id;
        settings[$"{prefix}:ParentId"] = parentId;
        settings[$"{prefix}:Name"] = name;
        settings[$"{prefix}:Key"] = key;
        settings[$"{prefix}:IsOn"] = "true";
        settings[$"{prefix}:CreatedAt"] = "2026-09-30T03:37:26Z";
        settings[$"{prefix}:UpdatedAt"] = "2026-09-30T03:37:26Z";
    }
}
