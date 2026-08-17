namespace Taf.Playwright.CSharp.Core.TestData;

/// <summary>
/// Every entity created during a scenario (usually via an API client) registers its own
/// cleanup here. CleanupAllAsync runs them in strict LIFO order — last created, first
/// torn down — so dependent entities (e.g. an order before its user) come apart safely.
/// Scoped per scenario in DI.
/// </summary>
public interface ITestDataRegistry
{
    void Register(Func<Task> cleanupAction);

    Task CleanupAllAsync();
}
