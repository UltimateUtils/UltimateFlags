using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using TestsBase.Exceptions;
using TestsBase.Utils;
using UltimateFlags.Abstraction.Exceptions.ServerFaults;
using UltimateFlags.Abstraction.Services;
using UltimateFlags.EF.IntegrationTests.Db;

namespace UltimateFlags.EF.IntegrationTests.Steps;

[Binding]
public class SaveFailureSteps
{
    private readonly ScenarioContext _scenarioContext;

    private readonly MyFlagDbContext _flagDbContext;

    private readonly IFlagCommandService _flagCommandService;

    private readonly IServiceScopeFactory _serviceScopeFactory;

    public SaveFailureSteps(
        ScenarioContext scenarioContext,
        MyFlagDbContext flagDbContext,
        IFlagCommandService flagCommandService,
        IServiceScopeFactory serviceScopeFactory)
    {
        _scenarioContext = scenarioContext;
        _flagDbContext = flagDbContext;
        _flagCommandService = flagCommandService;
        _serviceScopeFactory = serviceScopeFactory;
    }

    #region Given

    // Bypasses the service, so the children of the flag are left alive.
    [Given("only the flag, {Guid}, has been soft-deleted directly in the DB")]
    public async Task OnlyTheFlagHasBeenSoftDeletedDirectlyInTheDbAsync(Guid id)
    {
        DateTime utcNow = DateTime.UtcNow;

        int updatedCount =
            await
                _flagDbContext
                    .Flags
                    .IgnoreQueryFilters()
                    .Where(flag => flag.Id == id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(flag => flag.DeletedAt, utcNow));

        Assert.That(updatedCount, Is.EqualTo(1));
    }

    #endregion Given

    #region When

    [When("I try to purge the flag, {Guid}")]
    public void TryToPurgeTheFlag(Guid id)
    {
        try
        {
            _ = _flagCommandService.Purge(id);
            _scenarioContext.Set<Exception>(new NoException(), ContextKeys.ThrownExceptionKey);
        }
        catch (Exception e)
        {
            _scenarioContext.Set(e, ContextKeys.ThrownExceptionKey);
        }
    }

    [When("I try to purge async the flag, {Guid}")]
    public async Task TryToPurgeAsyncTheFlagAsync(Guid id)
    {
        try
        {
            _ = await _flagCommandService.PurgeAsync(id);
            _scenarioContext.Set<Exception>(new NoException(), ContextKeys.ThrownExceptionKey);
        }
        catch (Exception e)
        {
            _scenarioContext.Set(e, ContextKeys.ThrownExceptionKey);
        }
    }

    #endregion When

    #region Then

    [Then("FlagPurgeFailed exception is thrown with the DB error as its inner exception")]
    public void FlagPurgeFailedExceptionIsThrownWithTheDbErrorAsItsInnerException()
    {
        Exception x = _scenarioContext.Get<Exception>(ContextKeys.ThrownExceptionKey);

        Assert.That(x, Is.TypeOf<FlagPurgeFailed>());
        Assert.That(x.InnerException, Is.InstanceOf<DbUpdateException>());
    }

    [Then("the flag, {Guid}, still exists in the DB")]
    public async Task TheFlagStillExistsInTheDbAsync(Guid id)
    {
        // A fresh context, so the failed purge's tracked state does not hide the row.
        using IServiceScope serviceScope = _serviceScopeFactory.CreateScope();
        MyFlagDbContext flagDbContext = serviceScope.ServiceProvider.GetRequiredService<MyFlagDbContext>();

        bool exists =
            await
                flagDbContext
                    .Flags
                    .IgnoreQueryFilters()
                    .AnyAsync(flag => flag.Id == id);

        Assert.That(exists, Is.True);
    }

    #endregion Then
}
