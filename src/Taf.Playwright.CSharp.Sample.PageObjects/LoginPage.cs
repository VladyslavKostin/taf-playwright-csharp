using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Configuration;
using Taf.Playwright.CSharp.Core.Elements;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Sample.PageObjects;

/// <summary>Hosts both the "Login to your account" and "New User Signup!" forms — that's how
/// the real page is structured, so the Page Object models both even though the current
/// registration-flow scenario only exercises the login form.</summary>
public sealed class LoginPage(IPage page, IHealingReporter healingReporter, TafSettings settings)
    : AutomationExercisePageBase(page, healingReporter, settings)
{
    public override string UrlPath => "/login";

    public TextInput LoginEmailInput => TextInput(
        "Email address input in the \"Login to your account\" form",
        Page.Locator("[data-qa='login-email']"));

    public TextInput LoginPasswordInput => TextInput(
        "Password input in the \"Login to your account\" form",
        Page.Locator("[data-qa='login-password']"));

    public Button LoginButton => Button(
        "Login button in the \"Login to your account\" form",
        Page.Locator("[data-qa='login-button']"));

    public TextInput NewUserNameInput => TextInput(
        "Name input in the \"New User Signup!\" form",
        Page.Locator("[data-qa='signup-name']"));

    public TextInput NewUserEmailInput => TextInput(
        "Email input in the \"New User Signup!\" form",
        Page.Locator("[data-qa='signup-email']"));

    public Button SignupButton => Button(
        "Signup button in the \"New User Signup!\" form",
        Page.Locator("[data-qa='signup-button']"));
}
