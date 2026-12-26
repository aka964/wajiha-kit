using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Starter.IntegrationTests;

/// <summary>The tests read raw JSON, as a client does: a renamed field fails here instead of following along.</summary>
internal static class HttpHelpers
{
    public static async Task<JsonObject> SignInAsync(this HttpClient client, string username, string password = ApiFixture.Password)
    {
        var response = await client.PostAsJsonAsync("/v1/auth/login", new { username, password });
        return await response.ReadAsync(HttpStatusCode.OK);
    }

    public static async Task<HttpClient> SignedInAsync(this ApiFixture fixture, string username = ApiFixture.AdminUsername)
    {
        var client = fixture.Api.CreateClient();
        var session = await client.SignInAsync(username);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session["accessToken"]!.GetValue<string>());
        return client;
    }

    public static async Task<JsonObject> ReadAsync(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(expected == response.StatusCode, $"Expected {expected}, got {response.StatusCode}: {body}");
        return JsonNode.Parse(body)!.AsObject();
    }

    /// <summary>Checks the whole error shape, and the messages of the one field to blame when there is one.</summary>
    public static async Task<JsonObject> AssertProblemAsync(
        this HttpResponseMessage response, HttpStatusCode expected, string code, string? field = null)
    {
        var problem = await response.ReadAsync(expected);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(code, problem["code"]!.GetValue<string>());
        Assert.Equal((int)expected, problem["status"]!.GetValue<int>());
        Assert.NotEqual(code, problem["detail"]!.GetValue<string>());
        Assert.True(response.Headers.Contains("X-Correlation-Id"));
        Assert.Equal(field is null ? [] : [field], problem["errors"]?.AsObject().Select(error => error.Key) ?? []);
        return problem;
    }
}
