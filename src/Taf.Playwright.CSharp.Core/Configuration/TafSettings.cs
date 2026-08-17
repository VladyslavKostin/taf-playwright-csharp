namespace Taf.Playwright.CSharp.Core.Configuration;

public sealed class TafSettings
{
    public required string WebBaseUrl { get; init; }

    public required string ApiBaseUrl { get; init; }

    public bool Headless { get; init; } = true;

    public SelfHealingSettings SelfHealing { get; init; } = new();
}

public sealed class SelfHealingSettings
{
    public bool Enabled { get; init; } = true;

    public int ProbeTimeoutMs { get; init; } = 2000;
}
