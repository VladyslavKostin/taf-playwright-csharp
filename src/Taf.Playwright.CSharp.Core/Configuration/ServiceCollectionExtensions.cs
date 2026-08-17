using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Taf.Playwright.CSharp.Core.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTafConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.Get<TafSettings>()
            ?? throw new InvalidOperationException("Failed to bind TafSettings from configuration.");

        return services.AddSingleton(settings);
    }
}
