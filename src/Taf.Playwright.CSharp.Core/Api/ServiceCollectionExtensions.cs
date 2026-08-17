using Microsoft.Extensions.DependencyInjection;

namespace Taf.Playwright.CSharp.Core.Api;

public static class ServiceCollectionExtensions
{
    public static IHttpClientBuilder AddTafApiClient<TClient>(this IServiceCollection services)
        where TClient : BaseApiClient =>
        services.AddHttpClient<TClient>();
}
