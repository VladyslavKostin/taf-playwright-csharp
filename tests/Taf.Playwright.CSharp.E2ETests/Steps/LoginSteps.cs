using Reqnroll;
using Shouldly;
using Taf.Playwright.CSharp.Sample.ApiClients;
using Taf.Playwright.CSharp.Sample.PageObjects;

namespace Taf.Playwright.CSharp.E2ETests.Steps;

[Binding]
public class LoginSteps(LoginPage loginPage, HomePage homePage, ScenarioContext scenarioContext)
{
    [When("I log in with that user's credentials")]
    public async Task WhenILogInWithThatUsersCredentials()
    {
        var user = scenarioContext.Get<User>();

        await loginPage.NavigateToAsync();
        await loginPage.LoginEmailInput.FillAsync(user.Email);
        await loginPage.LoginPasswordInput.FillAsync(user.Password);
        await loginPage.LoginButton.ClickAsync();
        await homePage.WaitForLoadedAsync();
    }

    [Then("I should see that user logged in")]
    public async Task ThenIShouldSeeThatUserLoggedIn()
    {
        var user = scenarioContext.Get<User>();
        var loggedInText = await homePage.LoggedInAsText.GetTextAsync();
        loggedInText.ShouldContain(user.Name);
    }
}
