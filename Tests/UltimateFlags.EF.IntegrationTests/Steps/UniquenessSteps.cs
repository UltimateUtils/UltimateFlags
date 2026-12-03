using Microsoft.EntityFrameworkCore;
using Reqnroll;
using TestsBase.Exceptions;
using TestsBase.Utils;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.EF.IntegrationTests.Db;

namespace UltimateFlags.EF.IntegrationTests.Steps;

[Binding]
public class UniquenessSteps
{
    private readonly ScenarioContext _scenarioContext;

    private readonly MyFlagDbContext _flagDbContext;

    public UniquenessSteps(
        ScenarioContext scenarioContext,
        MyFlagDbContext flagDbContext)
    {
        _scenarioContext = scenarioContext;
        _flagDbContext = flagDbContext;
    }

    #region When

    // Bypasses the service-level duplicate check, so only the DB schema decides.
    [When("I insert the following flags directly into the DB")]
    public async Task InsertFlagsDirectlyIntoTheDbAsync(DataTable table)
    {
        IEnumerable<Flag> flags = table.CreateSet<Flag>();

        try
        {
            await _flagDbContext.Flags.AddRangeAsync(flags);
            _ = await _flagDbContext.SaveChangesAsync();
            _scenarioContext.Set<Exception>(new NoException(), ContextKeys.ThrownExceptionKey);
        }
        catch (Exception e)
        {
            _scenarioContext.Set(e, ContextKeys.ThrownExceptionKey);
        }
    }

    #endregion When

    #region Then

    [Then("the DB rejects the insert")]
    public void DbRejectsTheInsert()
    {
        Exception x = _scenarioContext.Get<Exception>(ContextKeys.ThrownExceptionKey);

        Assert.That(x, Is.InstanceOf<DbUpdateException>());
    }

    #endregion Then
}
