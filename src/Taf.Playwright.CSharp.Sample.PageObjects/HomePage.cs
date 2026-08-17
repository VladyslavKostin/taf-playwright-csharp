using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Configuration;
using Taf.Playwright.CSharp.Core.Elements;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Sample.PageObjects;

public sealed class HomePage(IPage page, IHealingReporter healingReporter, TafSettings settings)
    : AutomationExercisePageBase(page, healingReporter, settings)
{
    public override string UrlPath => "/";

    public Link SignupLoginLink => Link(
        "Signup / Login link in the main navigation",
        Page.Locator("a[href='/login']"));

    /// <summary>
    /// Self-healing demo (spec requirement): the primary candidate targets a data-qa attribute
    /// that would be the natural choice to write — but the real page never shipped one for this
    /// element, so resolution always falls through to the fallback. Verified live: a healing
    /// event is reported on every run against the real site, and the element still resolves.
    /// </summary>
    public Text LoggedInAsText => Text(
        "\"Logged in as <name>\" indicator in the header, shown after a successful login",
        Page.Locator("[data-qa='logged-in-as']"),
        Page.Locator("ul.nav.navbar-nav li").Filter(new LocatorFilterOptions { HasText = "Logged in as" }));
}
