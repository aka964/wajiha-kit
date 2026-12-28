using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace Starter.IntegrationTests;

/// <summary>What holds for every endpoint.</summary>
[Collection(ApiCollection.Name)]
public class HttpTests(ApiFixture fixture)
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_AnswersWithoutSignIn(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await fixture.Api.CreateClient().GetAsync(path)).StatusCode);

    [Fact]
    public async Task UnknownPath_IsAProblem_AndSaysNothingToAStranger()
    {
        var stranger = await fixture.Api.CreateClient().GetAsync("/v1/nothing-here");
        var user = await (await fixture.SignedInAsync()).GetAsync("/v1/nothing-here");

        await stranger.AssertProblemAsync(HttpStatusCode.Unauthorized, "UNAUTHENTICATED");
        await user.AssertProblemAsync(HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task WrongMethod_IsAProblem()
    {
        var client = await fixture.SignedInAsync();

        await (await client.PatchAsync("/v1/suppliers", null)).AssertProblemAsync(HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");
    }

    [Fact]
    public async Task WrongMediaType_IsAProblem()
    {
        var client = await fixture.SignedInAsync();

        var response = await client.PostAsync("/v1/suppliers", new StringContent("code=1", Encoding.UTF8, "text/plain"));

        await response.AssertProblemAsync(HttpStatusCode.UnsupportedMediaType, "UNSUPPORTED_MEDIA_TYPE");
    }

    [Theory]
    [InlineData("from-the-browser-1", true)]
    [InlineData("short", false)]
    [InlineData("has spaces and more", false)]
    public async Task CorrelationId_KeepsAWellFormedOne(string sent, bool isKept)
    {
        var client = fixture.Api.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", sent);

        var received = (await client.GetAsync("/health/live")).Headers.GetValues("X-Correlation-Id").Single();

        Assert.Equal(isKept, received == sent);
        Assert.NotEmpty(received);
    }

    [Theory]
    [InlineData("ar", "سجّل الدخول للمتابعة.")]
    [InlineData("ar-IQ,ar;q=0.9", "سجّل الدخول للمتابعة.")]
    [InlineData("en", "Sign in to continue.")]
    [InlineData("fr", "Sign in to continue.")]
    public async Task Messages_FollowTheLanguageOfTheRequest(string language, string expected)
    {
        var client = fixture.Api.CreateClient();
        client.DefaultRequestHeaders.Add("Accept-Language", language);

        var problem = await (await client.GetAsync("/v1/suppliers")).AssertProblemAsync(HttpStatusCode.Unauthorized, "UNAUTHENTICATED");

        Assert.Equal(expected, problem["detail"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("http://localhost:3000", true)]
    [InlineData("https://somewhere-else.example.com", false)]
    public async Task CrossOrigin_OnlyListedOrigins(string origin, bool isAllowed)
    {
        var client = fixture.Api.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", origin);

        var response = await client.GetAsync("/v1/suppliers");

        Assert.Equal(isAllowed, response.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowed) && allowed.Single() == origin);
        if (isAllowed)
        {
            Assert.Contains("X-Correlation-Id", string.Join(',', response.Headers.GetValues("Access-Control-Expose-Headers")), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task GuessableEndpoints_AreLimited()
    {
        await using var api = fixture.CreateApi(settings: ("RateLimit:GuessesPerMinute", "2"));
        var client = api.CreateClient();
        var guess = new { username = "nobody", password = "wrong-password" };
        await client.PostAsJsonAsync("/v1/auth/login", guess);
        await client.PostAsJsonAsync("/v1/auth/login", guess);

        var response = await client.PostAsJsonAsync("/v1/auth/login", guess);

        await response.AssertProblemAsync(HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS");
        Assert.NotNull(response.Headers.RetryAfter);
    }

    [Theory]
    [InlineData("Auth:SigningKey", "")]
    [InlineData("Auth:SigningKey", "too-short")]
    [InlineData("TimeZone", "")]
    [InlineData("TimeZone", "Mars/Olympus")]
    public void BadSettings_StopTheStart(string key, string value)
    {
        using var api = fixture.CreateApi(settings: (key, value));

        Assert.ThrowsAny<Exception>(() => api.CreateClient());
    }
}
