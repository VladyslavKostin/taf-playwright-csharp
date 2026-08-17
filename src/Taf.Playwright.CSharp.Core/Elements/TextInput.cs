using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class TextInput : UiElement
{
    public TextInput(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
        : base(description, healingReporter, probeTimeoutMs, locatorCandidates) { }

    public Task FillAsync(string value) =>
        ExecuteAsync(nameof(FillAsync), locator => locator.FillAsync(value));

    public Task ClearAsync() =>
        ExecuteAsync(nameof(ClearAsync), locator => locator.ClearAsync());

    public Task<string> GetValueAsync() =>
        ExecuteAsync(nameof(GetValueAsync), locator => locator.InputValueAsync());
}
