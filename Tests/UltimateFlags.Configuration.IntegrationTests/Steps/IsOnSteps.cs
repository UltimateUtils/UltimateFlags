using Reqnroll;
using UltimateFlags.Abstraction.Services;

namespace UltimateFlags.Configuration.IntegrationTests.Steps;

[Binding]
public class IsOnSteps
{
    private readonly ScenarioContext _scenarioContext;

    private readonly IFlagService _flagService;

    private readonly IFlagCacheService _flagCacheService;

    public IsOnSteps(
        ScenarioContext scenarioContext,
        IFlagService flagService,
        IFlagCacheService flagCacheService)
    {
        _scenarioContext = scenarioContext;
        _flagService = flagService;
        _flagCacheService = flagCacheService;
    }

    #region When

    [When("I call IsOn by key, {string}")]
    public void CallIsOnByKey(string key)
    {
        bool actual = _flagService.IsOn(key);

        _scenarioContext.Set(actual);
    }

    [When("I call IsOn cache by key, {string}")]
    public void CallIsOnCacheByKey(string key)
    {
        bool actual = _flagCacheService.IsOn(key);

        _scenarioContext.Set(actual);
    }

    #endregion When

    #region Then

    [Then("the response is {Boolean}")]
    public void ResponseIs(bool expected)
    {
        bool actual = _scenarioContext.Get<bool>();

        Assert.That(actual, Is.EqualTo(expected));
    }

    #endregion Then
}
