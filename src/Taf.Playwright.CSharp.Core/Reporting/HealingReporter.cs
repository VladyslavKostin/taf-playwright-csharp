using System.Collections.Concurrent;

namespace Taf.Playwright.CSharp.Core.Reporting;

/// <summary>
/// Scoped per scenario via DI (see ServiceCollectionExtensions in Task 5/12) — one instance
/// per test, so events never leak across scenarios running in parallel.
/// </summary>
public sealed class HealingReporter : IHealingReporter
{
    private readonly ConcurrentQueue<HealingEvent> _events = new();

    public IReadOnlyList<HealingEvent> Events => [.. _events];

    public void ReportHealed(HealingEvent healingEvent) => _events.Enqueue(healingEvent);
}
