namespace Taf.Playwright.CSharp.Sample.ApiClients;

/// <summary>Maps to automationexercise.com's createAccount/deleteAccount payload shape.</summary>
public sealed record User
{
    public required string Name { get; init; }

    public required string Email { get; init; }

    public required string Password { get; init; }

    public required string Title { get; init; }

    public required int BirthDate { get; init; }

    public required int BirthMonth { get; init; }

    public required int BirthYear { get; init; }

    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    public required string Company { get; init; }

    public required string Address1 { get; init; }

    public string Address2 { get; init; } = string.Empty;

    public required string Country { get; init; }

    public required string Zipcode { get; init; }

    public required string State { get; init; }

    public required string City { get; init; }

    public required string MobileNumber { get; init; }
}
