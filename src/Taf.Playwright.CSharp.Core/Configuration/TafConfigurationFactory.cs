using Microsoft.Extensions.Configuration;

namespace Taf.Playwright.CSharp.Core.Configuration;

/// <summary>
/// Layers appsettings.json &lt; appsettings.{environment}.json &lt; TAF_-prefixed env vars,
/// so CI/local overrides never require editing a checked-in file.
/// </summary>
public static class TafConfigurationFactory
{
    private const string EnvironmentVariablePrefix = "TAF_";

    public static IConfiguration Build(string basePath, string? environmentName = null)
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);

        if (!string.IsNullOrWhiteSpace(environmentName))
        {
            builder.AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: false);
        }

        return builder.AddEnvironmentVariables(prefix: EnvironmentVariablePrefix).Build();
    }
}
