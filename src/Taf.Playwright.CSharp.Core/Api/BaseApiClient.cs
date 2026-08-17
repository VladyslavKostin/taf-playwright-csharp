using System.Net.Http.Json;
using Taf.Playwright.CSharp.Core.Configuration;

namespace Taf.Playwright.CSharp.Core.Api;

/// <summary>
/// Facade over HttpClient that concrete Sample API clients build on. HttpClient always comes
/// from IHttpClientFactory (typed-client registration via AddTafApiClient&lt;T&gt;), never `new`'d.
/// </summary>
public abstract class BaseApiClient
{
    private readonly HttpClient _httpClient;

    protected BaseApiClient(HttpClient httpClient, TafSettings settings)
    {
        httpClient.BaseAddress ??= new Uri($"{settings.ApiBaseUrl.TrimEnd('/')}/");
        _httpClient = httpClient;
    }

    protected async Task<T> GetAsync<T>(string requestUri)
    {
        var response = await _httpClient.GetAsync(requestUri);
        response.EnsureSuccessStatusCode();
        return await ReadJsonAsync<T>(response, "GET", requestUri);
    }

    protected async Task<T> PostAsync<T>(string requestUri, object payload)
    {
        var response = await _httpClient.PostAsJsonAsync(requestUri, payload);
        response.EnsureSuccessStatusCode();
        return await ReadJsonAsync<T>(response, "POST", requestUri);
    }

    /// <summary>
    /// Not every API accepts JSON — automationexercise.com's account endpoints require
    /// application/x-www-form-urlencoded, confirmed against the live API. Kept alongside
    /// PostAsync&lt;T&gt; rather than replacing it, since JSON is still the common case for
    /// a buyer's own API.
    /// </summary>
    protected async Task<T> PostFormAsync<T>(string requestUri, IEnumerable<KeyValuePair<string, string>> formFields)
    {
        var response = await _httpClient.PostAsync(requestUri, new FormUrlEncodedContent(formFields));
        response.EnsureSuccessStatusCode();
        return await ReadJsonAsync<T>(response, "POST", requestUri);
    }

    protected async Task DeleteAsync(string requestUri)
    {
        var response = await _httpClient.DeleteAsync(requestUri);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>DELETE with a form-urlencoded body — non-standard HTTP, but that's what this
    /// demo API requires (deleteAccount takes email/password as DELETE body params).</summary>
    protected async Task<T> DeleteFormAsync<T>(string requestUri, IEnumerable<KeyValuePair<string, string>> formFields)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, requestUri)
        {
            Content = new FormUrlEncodedContent(formFields),
        };
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await ReadJsonAsync<T>(response, "DELETE", requestUri);
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string method, string requestUri) =>
        await response.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException($"Response body for {method} {requestUri} deserialized to null.");
}
