using Shouldly;
using Taf.Playwright.CSharp.Core.TestData;

namespace Taf.Playwright.CSharp.Core.Tests;

[TestFixture]
public class TestDataRegistryTests
{
    [Test]
    public async Task CleanupAllAsync_RunsRegisteredActions_InLifoOrder()
    {
        var registry = new TestDataRegistry();
        var executionOrder = new List<string>();

        registry.Register(() => { executionOrder.Add("first"); return Task.CompletedTask; });
        registry.Register(() => { executionOrder.Add("second"); return Task.CompletedTask; });
        registry.Register(() => { executionOrder.Add("third"); return Task.CompletedTask; });

        await registry.CleanupAllAsync();

        executionOrder.ShouldBe(["third", "second", "first"]);
    }

    [Test]
    public async Task CleanupAllAsync_ContinuesPastFailures_AndRunsEveryRegisteredAction()
    {
        var registry = new TestDataRegistry();
        var executionOrder = new List<string>();

        registry.Register(() => { executionOrder.Add("first"); return Task.CompletedTask; });
        registry.Register(() => throw new InvalidOperationException("cleanup boom"));
        registry.Register(() => { executionOrder.Add("third"); return Task.CompletedTask; });

        var ex = await Should.ThrowAsync<AggregateException>(() => registry.CleanupAllAsync());

        executionOrder.ShouldBe(["third", "first"]);
        ex.InnerExceptions.Count.ShouldBe(1);
        ex.InnerExceptions[0].ShouldBeOfType<InvalidOperationException>();
    }

    [Test]
    public async Task CleanupAllAsync_WithNoRegisteredActions_CompletesWithoutError()
    {
        var registry = new TestDataRegistry();

        await Should.NotThrowAsync(() => registry.CleanupAllAsync());
    }
}
