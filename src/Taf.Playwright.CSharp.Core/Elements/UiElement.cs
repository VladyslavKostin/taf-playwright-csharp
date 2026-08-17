using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Reporting;

namespace Taf.Playwright.CSharp.Core.Elements;

/// <summary>
/// Base for every element wrapper (Button, TextInput, Dropdown, ...). Every element carries
/// a human-readable description (used in error messages and healing reports) and an ordered
/// list of locator candidates: the first one that resolves within the probe timeout wins.
/// A non-primary success is reported as a healing event, not silently accepted — see
/// <see cref="IHealingReporter"/>.
/// </summary>
public abstract class UiElement
{
    private readonly IReadOnlyList<ILocator> _locatorCandidates;
    private readonly IHealingReporter _healingReporter;
    private readonly float _probeTimeoutMs;

    protected UiElement(string description, IHealingReporter healingReporter, int probeTimeoutMs, params ILocator[] locatorCandidates)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Every UiElement requires a non-empty description.", nameof(description));
        }

        if (locatorCandidates is null || locatorCandidates.Length == 0)
        {
            throw new ArgumentException("At least one locator candidate is required.", nameof(locatorCandidates));
        }

        Description = description;
        _healingReporter = healingReporter ?? throw new ArgumentNullException(nameof(healingReporter));
        _probeTimeoutMs = probeTimeoutMs;
        _locatorCandidates = locatorCandidates;
    }

    public string Description { get; }

    protected Task ExecuteAsync(string action, Func<ILocator, Task> act) =>
        AllureReportingHelper.StepAsync(Description, action, async () =>
        {
            var locator = await ResolveAsync(action);
            await act(locator);
        });

    protected Task<T> ExecuteAsync<T>(string action, Func<ILocator, Task<T>> act) =>
        AllureReportingHelper.StepAsync(Description, action, async () =>
        {
            var locator = await ResolveAsync(action);
            return await act(locator);
        });

    private async Task<ILocator> ResolveAsync(string action)
    {
        var attemptedSelectors = new List<string>(_locatorCandidates.Count);

        for (var candidateIndex = 0; candidateIndex < _locatorCandidates.Count; candidateIndex++)
        {
            var candidate = _locatorCandidates[candidateIndex];
            var selectorDescription = Describe(candidate);
            attemptedSelectors.Add(selectorDescription);

            try
            {
                await candidate.WaitForAsync(new LocatorWaitForOptions { Timeout = _probeTimeoutMs });
            }
            catch (Exception ex) when (ex is TimeoutException or PlaywrightException)
            {
                // TimeoutException here is System.TimeoutException (thrown by Playwright's
                // connection layer on probe timeout), not a Playwright-specific type —
                // verified empirically; PlaywrightException covers other resolution failures
                // (e.g. strict-mode violations from an ambiguous selector).
                continue;
            }

            if (candidateIndex > 0)
            {
                _healingReporter.ReportHealed(new HealingEvent(
                    Description: Description,
                    Action: action,
                    PrimarySelector: Describe(_locatorCandidates[0]),
                    HealedSelector: selectorDescription,
                    CandidateIndex: candidateIndex,
                    OccurredAtUtc: DateTimeOffset.UtcNow));
            }

            return candidate;
        }

        throw new ElementNotFoundException(Description, action, attemptedSelectors);
    }

    private static string Describe(ILocator locator) => locator.ToString() ?? "<locator>";
}
