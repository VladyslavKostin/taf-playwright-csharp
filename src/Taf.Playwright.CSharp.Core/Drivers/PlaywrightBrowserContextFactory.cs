using Microsoft.Playwright;
using Taf.Playwright.CSharp.Core.Configuration;

namespace Taf.Playwright.CSharp.Core.Drivers;

public sealed class PlaywrightBrowserContextFactory(TafSettings settings) : IBrowserContextFactory, IAsyncDisposable, IDisposable
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;

    public async Task<IPage> CreatePageAsync()
    {
        _playwright ??= await Microsoft.Playwright.Playwright.CreateAsync();
        _browser ??= await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = settings.Headless });
        _context ??= await _browser.NewContextAsync();
        return await _context.NewPageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.CloseAsync();
        }

        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }

        _playwright?.Dispose();
    }

    /// <summary>
    /// Bridges to DisposeAsync — required because the Reqnroll+Microsoft.Extensions.DependencyInjection
    /// plugin's scope teardown calls the synchronous Dispose(), and this class must not throw
    /// there (verified live: Playwright's own IPage, which only implements IAsyncDisposable and
    /// which we don't control, does throw in that exact spot — see Sample.PageObjects' Hooks for
    /// how IPage itself is kept out of the scoped DI container entirely to avoid the same crash).
    /// Blocking on the async cleanup is safe here: a test host has no captured
    /// SynchronizationContext to deadlock against.
    /// </summary>
    public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();
}
