using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll.Microsoft.Extensions.DependencyInjection;
using Taf.Playwright.CSharp.Core.Api;
using Taf.Playwright.CSharp.Core.Configuration;
using Taf.Playwright.CSharp.Core.Drivers;
using Taf.Playwright.CSharp.Core.Reporting;
using Taf.Playwright.CSharp.Core.TestData;
using Taf.Playwright.CSharp.Sample.ApiClients;
using Taf.Playwright.CSharp.Sample.PageObjects;

namespace Taf.Playwright.CSharp.E2ETests.Hooks;

public static class TestDependencies
{
    /// <summary>
    /// Binding classes (steps, hooks) are resolved directly through this
    /// Microsoft.Extensions.DependencyInjection container by the Reqnroll DI plugin — so
    /// anything a step/Page Object constructor needs must be resolvable *within this graph*,
    /// not just in Reqnroll's own BoDi container.
    /// </summary>
    [ScenarioDependencies]
    public static IServiceCollection CreateServices()
    {
        var services = new ServiceCollection();

        var environmentName = Environment.GetEnvironmentVariable("TAF_ENVIRONMENT");
        var configuration = TafConfigurationFactory.Build(AppContext.BaseDirectory, environmentName);
        var settings = configuration.Get<TafSettings>()
            ?? throw new InvalidOperationException("Failed to bind TafSettings from configuration.");

        services.AddSingleton(settings);
        services.AddTafTestDataRegistry();
        services.AddTafApiClient<UserApiClient>();
        services.AddScoped<IHealingReporter, HealingReporter>();

        // IBrowserContextFactory.CreatePageAsync() is async, but this method must be
        // synchronous, so the browser/page are bootstrapped directly here (bypassing
        // AddTafBrowserDriver's scoped-factory registration, which is fine for DI containers
        // that support async resolution but not for this one) and registered as pre-built
        // SINGLETON INSTANCES, not factories. That distinction matters: AddSingleton(instance)
        // does not hand disposal ownership to the container, whereas a factory registration
        // does — and the Reqnroll+MS.DI plugin's scope teardown calls the synchronous
        // Dispose(), which throws for Playwright's IPage (IAsyncDisposable-only, confirmed
        // live). Both are disposed explicitly instead, in ScenarioHooks.AfterScenario.
        var browserContextFactory = new PlaywrightBrowserContextFactory(settings);
        var page = browserContextFactory.CreatePageAsync().GetAwaiter().GetResult();
        services.AddSingleton<IBrowserContextFactory>(browserContextFactory);
        services.AddSingleton(page);

        services.AddScoped<LoginPage>();
        services.AddScoped<HomePage>();

        return services;
    }
}
