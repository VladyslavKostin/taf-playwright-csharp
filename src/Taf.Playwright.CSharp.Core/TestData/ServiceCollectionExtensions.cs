using Microsoft.Extensions.DependencyInjection;

namespace Taf.Playwright.CSharp.Core.TestData;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTafTestDataRegistry(this IServiceCollection services) =>
        services.AddScoped<ITestDataRegistry, TestDataRegistry>();
}
