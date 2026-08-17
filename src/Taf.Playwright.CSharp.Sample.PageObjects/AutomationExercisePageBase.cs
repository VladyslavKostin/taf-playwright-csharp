using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Configuration;
using Taf.Playwright.CSharp.Core.Pages;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Sample.PageObjects;

/// <summary>
/// Site-specific concerns isolated here, not in Core.BasePage — a buyer replacing this whole
/// project for their own app starts with zero automationexercise.com baggage.
/// </summary>
public abstract class AutomationExercisePageBase(IPage page, IHealingReporter healingReporter, TafSettings settings)
    : BasePage(page, healingReporter, settings)
{
    /// <summary>
    /// automationexercise.com shows a Funding Choices cookie-consent dialog (verified live)
    /// that intercepts all pointer events until dismissed — every navigation must clear it.
    /// It only appears once per browser context, so this is a no-op on subsequent navigations.
    /// </summary>
    protected override async Task DismissOverlaysAsync()
    {
        var consentButton = Page.Locator("button.fc-cta-consent");
        if (await consentButton.CountAsync() == 0)
        {
            return;
        }

        await consentButton.ClickAsync();
        await Page.Locator(".fc-consent-root").WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Hidden,
            Timeout = 5000,
        });
    }
}
