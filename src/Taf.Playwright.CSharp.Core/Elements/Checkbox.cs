using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class Checkbox : UiElement
{
    public Checkbox(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
        : base(description, healingReporter, probeTimeoutMs, locatorCandidates) { }

    public Task CheckAsync() =>
        ExecuteAsync(nameof(CheckAsync), locator => locator.CheckAsync());

    public Task UncheckAsync() =>
        ExecuteAsync(nameof(UncheckAsync), locator => locator.UncheckAsync());

    public Task<bool> IsCheckedAsync() =>
        ExecuteAsync(nameof(IsCheckedAsync), locator => locator.IsCheckedAsync());
}
