using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class Dropdown : UiElement
{
    public Dropdown(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
        : base(description, healingReporter, probeTimeoutMs, locatorCandidates) { }

    public Task SelectByTextAsync(string optionText) =>
        ExecuteAsync(nameof(SelectByTextAsync),
            locator => locator.SelectOptionAsync(new SelectOptionValue { Label = optionText }));

    public Task<string> GetSelectedTextAsync() =>
        ExecuteAsync(nameof(GetSelectedTextAsync), locator => locator.InputValueAsync());
}
