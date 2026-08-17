using Taf.Playwright.CSharp.Core.Api;
using Taf.Playwright.CSharp.Core.Configuration;
using Taf.Playwright.CSharp.Core.TestData;

namespace Taf.Playwright.CSharp.Sample.ApiClients;

/// <summary>
/// automationexercise.com's account endpoints always return HTTP 200 regardless of business
/// outcome (confirmed live: a duplicate-email failure is HTTP 200 with body
/// {"responseCode": 400, ...}) — so success/failure has to be read from the JSON body's
/// responseCode, not trusted from BaseApiClient's transport-level EnsureSuccessStatusCode.
/// </summary>
public sealed class UserApiClient(HttpClient httpClient, TafSettings settings, ITestDataRegistry testDataRegistry)
    : BaseApiClient(httpClient, settings), IApiEndpoint<User>
{
    public async Task<User> CreateAsync(User user)
    {
        var response = await PostFormAsync<AccountResponse>("createAccount", BuildFormFields(user));
        if (response.ResponseCode != 201)
        {
            throw new InvalidOperationException($"createAccount failed for {user.Email}: [{response.ResponseCode}] {response.Message}");
        }

        testDataRegistry.Register(() => DeleteAsync(user));
        return user;
    }

    public async Task DeleteAsync(User user)
    {
        var response = await DeleteFormAsync<AccountResponse>("deleteAccount", new Dictionary<string, string>
        {
            ["email"] = user.Email,
            ["password"] = user.Password,
        });

        if (response.ResponseCode != 200)
        {
            throw new InvalidOperationException($"deleteAccount failed for {user.Email}: [{response.ResponseCode}] {response.Message}");
        }
    }

    private static Dictionary<string, string> BuildFormFields(User user) => new()
    {
        ["name"] = user.Name,
        ["email"] = user.Email,
        ["password"] = user.Password,
        ["title"] = user.Title,
        ["birth_date"] = user.BirthDate.ToString(),
        ["birth_month"] = user.BirthMonth.ToString(),
        ["birth_year"] = user.BirthYear.ToString(),
        ["firstname"] = user.FirstName,
        ["lastname"] = user.LastName,
        ["company"] = user.Company,
        ["address1"] = user.Address1,
        ["address2"] = user.Address2,
        ["country"] = user.Country,
        ["zipcode"] = user.Zipcode,
        ["state"] = user.State,
        ["city"] = user.City,
        ["mobile_number"] = user.MobileNumber,
    };

    private sealed record AccountResponse(int ResponseCode, string Message);
}
