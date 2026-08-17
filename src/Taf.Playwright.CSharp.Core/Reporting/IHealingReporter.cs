namespace Taf.Playwright.CSharp.Core.Reporting;

/// <summary>
/// Collects self-healing events for a scenario. A non-primary-candidate success is a
/// warning-level signal, not a silent pass — see Task 8 for the Allure attachment that
/// surfaces this collection at the end of a run.
/// </summary>
public interface IHealingReporter
{
    IReadOnlyList<HealingEvent> Events { get; }

    void ReportHealed(HealingEvent healingEvent);
}
