using Microsoft.Playwright;
using Reqnroll;
using Taf.Playwright.CSharp.Core.Drivers;
using Taf.Playwright.CSharp.Core.Reporting;
using Taf.Playwright.CSharp.Core.TestData;

namespace Taf.Playwright.CSharp.E2ETests.Hooks;

[Binding]
public class ScenarioHooks(
    ITestDataRegistry testDataRegistry,
    IHealingReporter healingReporter,
    IBrowserContextFactory browserContextFactory,
    IPage page)
{
    [AfterScenario]
    public async Task AfterScenario(ScenarioContext scenarioContext)
    {
        if (scenarioContext.TestError is not null)
        {
            var screenshotBytes = await page.ScreenshotAsync();
            AllureReportingHelper.AttachScreenshot("Failure screenshot", screenshotBytes);
        }

        AllureReportingHelper.AttachHealingReport(healingReporter);

        // Runs regardless of pass/fail — LIFO order guarantees dependent entities come apart safely.
        await testDataRegistry.CleanupAllAsync();

        // Registered as a pre-built singleton instance (see TestDependencies), so the
        // container never disposes it automatically — done explicitly here instead.
        await browserContextFactory.DisposeAsync();
    }
}
