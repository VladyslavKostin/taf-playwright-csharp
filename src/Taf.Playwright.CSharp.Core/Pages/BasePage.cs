using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Configuration;
using Taf.Playwright.CSharp.Core.Elements;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Pages;

/// <summary>
/// Every Page Object gets a direct-navigation UrlPath, not just click-chain transitions.
/// Element factory methods (Button, TextInput, ...) supply the healing reporter and probe
/// timeout automatically, so Page Objects only ever declare description + locator candidates.
/// </summary>
public abstract class BasePage
{
    private readonly TafSettings _settings;

    protected BasePage(IPage page, IHealingReporter healingReporter, TafSettings settings)
    {
        Page = page;
        HealingReporter = healingReporter;
        _settings = settings;
    }

    public abstract string UrlPath { get; }

    protected IPage Page { get; }

    protected IHealingReporter HealingReporter { get; }

    public async Task NavigateToAsync()
    {
        var url = $"{_settings.WebBaseUrl.TrimEnd('/')}/{UrlPath.TrimStart('/')}";
        await Page.GotoAsync(url);
        await WaitForLoadedAsync();
        await DismissOverlaysAsync();
    }

    /// <summary>
    /// No-op by default — deliberately not implemented here. Cookie-consent banners, chat
    /// widgets, etc. are specific to a given site, not something the generic framework should
    /// assume. A buyer's own site gets its own override; see
    /// Sample.PageObjects' intermediate base class for this demo's example (a real,
    /// verified-live overlay on automationexercise.com).
    /// </summary>
    protected virtual Task DismissOverlaysAsync() => Task.CompletedTask;

    /// <summary>
    /// Defaults to LoadState.Load, not NetworkIdle — verified live against
    /// automationexercise.com that NetworkIdle can hang/timeout indefinitely on real sites
    /// with persistent third-party traffic (ads, analytics, consent-management SDKs). Pages
    /// with content that loads after the Load event should override this with a wait on a
    /// specific key locator instead, which is the more robust real-world pattern anyway.
    /// </summary>
    public virtual Task WaitForLoadedAsync() =>
        Page.WaitForLoadStateAsync(LoadState.Load);

    protected Button Button(string description, params ILocator[] locatorCandidates) =>
        new(description, HealingReporter, _settings.SelfHealing.ProbeTimeoutMs, locatorCandidates);

    protected TextInput TextInput(string description, params ILocator[] locatorCandidates) =>
        new(description, HealingReporter, _settings.SelfHealing.ProbeTimeoutMs, locatorCandidates);

    protected Dropdown Dropdown(string description, params ILocator[] locatorCandidates) =>
        new(description, HealingReporter, _settings.SelfHealing.ProbeTimeoutMs, locatorCandidates);

    protected Checkbox Checkbox(string description, params ILocator[] locatorCandidates) =>
        new(description, HealingReporter, _settings.SelfHealing.ProbeTimeoutMs, locatorCandidates);

    protected Text Text(string description, params ILocator[] locatorCandidates) =>
        new(description, HealingReporter, _settings.SelfHealing.ProbeTimeoutMs, locatorCandidates);

    protected Link Link(string description, params ILocator[] locatorCandidates) =>
        new(description, HealingReporter, _settings.SelfHealing.ProbeTimeoutMs, locatorCandidates);
}
