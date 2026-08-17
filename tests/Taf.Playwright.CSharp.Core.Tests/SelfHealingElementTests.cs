using Microsoft.Playwright;
using Shouldly;
using Taf.Playwright.CSharp.Core.Elements;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Tests;

[TestFixture]
public class SelfHealingElementTests
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IPage _page = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        _page = await _browser.NewPageAsync();
        await _page.SetContentAsync("<html><body><button data-testid='real-login-btn'>Log in</button></body></html>");
    }

    [TearDown]
    public async Task TearDown() => await _page.CloseAsync();

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _browser.CloseAsync();
        _playwright.Dispose();
    }

    private sealed class TestButton(string description, IHealingReporter reporter, int probeTimeoutMs, params ILocator[] candidates)
        : UiElement(description, reporter, probeTimeoutMs, candidates)
    {
        public Task ClickAsync() => ExecuteAsync(nameof(ClickAsync), l => l.ClickAsync());
    }

    [Test]
    public async Task FallbackCandidate_Succeeds_And_ReportsHealing()
    {
        var reporter = new HealingReporter();
        var button = new TestButton(
            "Login button (test)",
            reporter,
            probeTimeoutMs: 500,
            _page.GetByTestId("stale-id-that-does-not-exist"),
            _page.GetByTestId("real-login-btn"));

        await button.ClickAsync();

        reporter.Events.Count.ShouldBe(1);
        reporter.Events[0].CandidateIndex.ShouldBe(1);
        reporter.Events[0].Description.ShouldBe("Login button (test)");
    }

    [Test]
    public void AllCandidatesFail_ThrowsElementNotFoundException_WithDescriptionAndSelectors()
    {
        var reporter = new HealingReporter();
        var button = new TestButton(
            "Login button (test)",
            reporter,
            probeTimeoutMs: 300,
            _page.GetByTestId("stale-id-1"),
            _page.GetByTestId("stale-id-2"));

        var ex = Assert.ThrowsAsync<ElementNotFoundException>(() => button.ClickAsync());

        ex!.Message.ShouldContain("Login button (test)");
        ex.AttemptedSelectors.Count.ShouldBe(2);
        reporter.Events.ShouldBeEmpty();
    }

    [Test]
    public async Task PrimaryCandidate_Succeeds_DoesNotReportHealing()
    {
        var reporter = new HealingReporter();
        var button = new TestButton(
            "Login button (test)",
            reporter,
            probeTimeoutMs: 500,
            _page.GetByTestId("real-login-btn"));

        await button.ClickAsync();

        reporter.Events.ShouldBeEmpty();
    }
}
