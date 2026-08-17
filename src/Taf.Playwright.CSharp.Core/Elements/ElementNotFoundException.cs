namespace Taf.Playwright.CSharp.Core.Elements;

public sealed class ElementNotFoundException : Exception
{
    public ElementNotFoundException(string description, string action, IReadOnlyList<string> attemptedSelectors)
        : base(BuildMessage(description, action, attemptedSelectors))
    {
        Description = description;
        Action = action;
        AttemptedSelectors = attemptedSelectors;
    }

    public string Description { get; }

    public string Action { get; }

    public IReadOnlyList<string> AttemptedSelectors { get; }

    private static string BuildMessage(string description, string action, IReadOnlyList<string> attemptedSelectors) =>
        $"\"{description}\" not found for action '{action}' — tried: [{string.Join(", ", attemptedSelectors)}]";
}
