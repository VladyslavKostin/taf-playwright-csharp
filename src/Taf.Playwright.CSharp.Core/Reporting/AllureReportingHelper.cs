using System.Text;
using Allure.Net.Commons;

namespace Taf.Playwright.CSharp.Core.Reporting;

/// <summary>
/// Thin wrapper over Allure.Net.Commons' static AllureApi. Direct dependency is a deliberate,
/// pragmatic choice — this template has exactly one reporting backend, so an IStepReporter
/// abstraction layer would be premature indirection, not a real design need.
/// </summary>
public static class AllureReportingHelper
{
    public static Task StepAsync(string description, string action, Func<Task> act) =>
        AllureApi.Step($"{action} on \"{description}\"", act);

    public static Task<T> StepAsync<T>(string description, string action, Func<Task<T>> act) =>
        AllureApi.Step($"{action} on \"{description}\"", act);

    public static void AttachScreenshot(string name, byte[] pngBytes) =>
        AllureApi.AddAttachment(name, "image/png", pngBytes, ".png");

    public static void AttachHttpExchange(string name, string content) =>
        AllureApi.AddAttachment(name, "application/json", Encoding.UTF8.GetBytes(content), ".json");

    public static void AttachTrace(string tracePath) =>
        AllureApi.AddAttachment(tracePath, "Playwright trace", "application/zip");

    /// <summary>
    /// A non-primary-candidate resolution is a maintenance signal, not a silent pass — this
    /// attaches every healing event from the scenario as a warning-level report entry.
    /// </summary>
    public static void AttachHealingReport(IHealingReporter healingReporter)
    {
        if (healingReporter.Events.Count == 0)
        {
            return;
        }

        var lines = healingReporter.Events.Select(healingEvent =>
            $"⚠ Healed: \"{healingEvent.Description}\" ({healingEvent.Action}) — " +
            $"primary locator failed, resolved via candidate #{healingEvent.CandidateIndex} ({healingEvent.HealedSelector})");

        var report = string.Join(Environment.NewLine, lines);
        AllureApi.AddAttachment("Self-Healing Report", "text/plain", Encoding.UTF8.GetBytes(report), ".txt");
    }
}
