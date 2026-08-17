namespace Taf.Playwright.CSharp.Core.Reporting;

public sealed record HealingEvent(
    string Description,
    string Action,
    string PrimarySelector,
    string HealedSelector,
    int CandidateIndex,
    DateTimeOffset OccurredAtUtc);
