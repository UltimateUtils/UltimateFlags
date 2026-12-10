using Reqnroll;
using TestsBase.Utils;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;

namespace UltimateFlags.EF.IntegrationTests.Steps;

[Binding]
public class PurgeErrorsSteps
{
    private readonly ScenarioContext _scenarioContext;

    public PurgeErrorsSteps(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    #region Then

    [Then("FlagNotDeleted exception is thrown")]
    public void FlagNotDeletedExceptionIsThrown()
    {
        Exception x = _scenarioContext.Get<Exception>(ContextKeys.ThrownExceptionKey);

        Assert.That(x, Is.TypeOf<FlagNotDeleted>());
    }

    #endregion Then
}
