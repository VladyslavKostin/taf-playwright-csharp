namespace Taf.Playwright.CSharp.Core.TestData;

public sealed class TestDataRegistry : ITestDataRegistry
{
    private readonly Stack<Func<Task>> _cleanupActions = new();

    public void Register(Func<Task> cleanupAction) => _cleanupActions.Push(cleanupAction);

    public async Task CleanupAllAsync()
    {
        List<Exception>? failures = null;

        while (_cleanupActions.Count > 0)
        {
            var cleanupAction = _cleanupActions.Pop();
            try
            {
                await cleanupAction();
            }
            catch (Exception ex)
            {
                (failures ??= []).Add(ex);
            }
        }

        if (failures is { Count: > 0 })
        {
            throw new AggregateException("One or more test data cleanup actions failed.", failures);
        }
    }
}
