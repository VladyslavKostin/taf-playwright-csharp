using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class Link : UiElement
{
    public Link(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
        : base(description, healingReporter, probeTimeoutMs, locatorCandidates) { }

    public Task ClickAsync() =>
        ExecuteAsync(nameof(ClickAsync), locator => locator.ClickAsync());

    public Task<string?> GetHrefAsync() =>
        ExecuteAsync(nameof(GetHrefAsync), locator => locator.GetAttributeAsync("href"));
}
