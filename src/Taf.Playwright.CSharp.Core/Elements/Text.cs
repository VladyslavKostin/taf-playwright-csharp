using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class Text : UiElement
{
    public Text(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
        : base(description, healingReporter, probeTimeoutMs, locatorCandidates) { }

    public Task<string> GetTextAsync() =>
        ExecuteAsync(nameof(GetTextAsync), locator => locator.InnerTextAsync());
}
