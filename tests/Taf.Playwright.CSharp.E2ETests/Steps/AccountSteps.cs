using Reqnroll;
using Taf.Playwright.CSharp.Sample.ApiClients;
using Taf.Playwright.CSharp.Sample.TestDataBuilders;

namespace Taf.Playwright.CSharp.E2ETests.Steps;

/// <summary>Reusable ACTION steps for account lifecycle — not tied to any one feature, so
/// other scenarios (checkout-as-new-user, etc.) can reuse "a new user account has been
/// created via the API" without duplicating it.</summary>
[Binding]
public class AccountSteps(UserApiClient userApiClient, ScenarioContext scenarioContext)
{
    [Given("a new user account has been created via the API")]
    public async Task GivenANewUserAccountHasBeenCreatedViaTheApi()
    {
        var user = new UserBuilder().Build();
        await userApiClient.CreateAsync(user);
        scenarioContext.Set(user);
    }
}
