using Bogus;
using Taf.Playwright.CSharp.Core.TestData;
using Taf.Playwright.CSharp.Sample.ApiClients;

namespace Taf.Playwright.CSharp.Sample.TestDataBuilders;

/// <summary>
/// automationexercise.com's registration form only accepts a fixed set of countries in its
/// dropdown — Bogus's Address.Country() would produce values the site rejects, so this list
/// is curated from the real site instead of generated.
/// </summary>
public sealed class UserBuilder : IDataBuilder<User>
{
    private static readonly string[] SupportedCountries =
        ["India", "United States", "Canada", "Australia", "Israel", "New Zealand", "Singapore"];

    private readonly Faker _faker = new();
    private string? _email;

    public UserBuilder WithEmail(string email)
    {
        _email = email;
        return this;
    }

    public User Build()
    {
        var firstName = _faker.Name.FirstName();
        var lastName = _faker.Name.LastName();

        return new User
        {
            Name = $"{firstName} {lastName}",
            Email = _email ?? _faker.Internet.Email(firstName, lastName),
            Password = _faker.Internet.Password(length: 12, prefix: "Aa1!"),
            Title = _faker.PickRandom("Mr", "Mrs"),
            BirthDate = _faker.Random.Int(1, 28),
            BirthMonth = _faker.Random.Int(1, 12),
            BirthYear = _faker.Random.Int(1970, 2005),
            FirstName = firstName,
            LastName = lastName,
            Company = _faker.Company.CompanyName(),
            Address1 = _faker.Address.StreetAddress(),
            Address2 = _faker.Address.SecondaryAddress(),
            Country = _faker.PickRandom(SupportedCountries),
            Zipcode = _faker.Address.ZipCode(),
            State = _faker.Address.State(),
            City = _faker.Address.City(),
            MobileNumber = _faker.Phone.PhoneNumber("##########"),
        };
    }
}
