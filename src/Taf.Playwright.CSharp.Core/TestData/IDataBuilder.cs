namespace Taf.Playwright.CSharp.Core.TestData;

/// <summary>
/// Contract for Bogus-backed data builders (see Sample.TestDataBuilders). Fluent With...()
/// overrides are implementer-specific, not part of this contract — only Build() is guaranteed.
/// </summary>
public interface IDataBuilder<T>
{
    T Build();
}
