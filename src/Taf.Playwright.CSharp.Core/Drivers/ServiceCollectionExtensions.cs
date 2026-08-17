using Microsoft.Extensions.DependencyInjection;

namespace Taf.Playwright.CSharp.Core.Drivers;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTafBrowserDriver(this IServiceCollection services) =>
        services.AddScoped<IBrowserContextFactory, PlaywrightBrowserContextFactory>();
}
