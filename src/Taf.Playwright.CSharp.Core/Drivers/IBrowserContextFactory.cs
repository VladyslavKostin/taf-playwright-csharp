using Microsoft.Playwright;

namespace Taf.Playwright.CSharp.Core.Drivers;

/// <summary>
/// Lazily creates one browser/context/page per scenario. No static Page/Driver field anywhere
/// in Core. IAsyncDisposable is part of the contract, not just the concrete implementation —
/// any real implementation of this factory owns browser resources that need tearing down, and
/// callers (Hooks) need to be able to dispose it regardless of which implementation is wired up.
/// </summary>
public interface IBrowserContextFactory : IAsyncDisposable
{
    Task<IPage> CreatePageAsync();
}
