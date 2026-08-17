namespace Taf.Playwright.CSharp.Core.Api;

/// <summary>
/// Standard create/delete contract for an API resource. Implementing this lets
/// ITestDataRegistry register cleanup generically: registry.Register(() => endpoint.DeleteAsync(created)).
/// </summary>
public interface IApiEndpoint<T>
{
    Task<T> CreateAsync(T entity);

    Task DeleteAsync(T entity);
}
