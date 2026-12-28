using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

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
    [InlineData("10.1.2.3", "203.0.113.7", "203.0.113.8", false)]
    [InlineData("10.1.2.3", "203.0.113.7", "203.0.113.7", true)]
    // The visitor adds an address in front, the proxy adds the visitor's own after it.
    [InlineData("10.1.2.3", "1.1.1.1, 203.0.113.7", "2.2.2.2, 203.0.113.7", true)]
    // Not from the proxy: what it says about itself is not believed.
    [InlineData("198.51.100.1", "203.0.113.7", "203.0.113.8", true)]
    public async Task SignInLimit_CountsTheVisitor_NotTheProxy(string from, string first, string second, bool isLimited)
    {
        await using var api = fixture.CreateApi(settings: [("RateLimit:GuessesPerMinute", "1"), ("Proxy:Networks:0", "10.0.0.0/8")])
            .WithWebHostBuilder(host => host.ConfigureTestServices(
                services => services.AddSingleton<IStartupFilter>(new CallsFrom(IPAddress.Parse(from)))));
        var client = api.CreateClient();

        await GuessAsync(first);
        var response = await GuessAsync(second);

        Assert.Equal(isLimited ? HttpStatusCode.TooManyRequests : HttpStatusCode.Unauthorized, response.StatusCode);

        Task<HttpResponseMessage> GuessAsync(string forwardedFor) => client.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/v1/auth/login")
        {
            Headers = { { "X-Forwarded-For", forwardedFor } },
            Content = JsonContent.Create(new { username = "nobody", password = "wrong-password" }),
        });
    }

    /// <summary>The test server has no network: this gives each request the address it comes from.</summary>
    private sealed class CallsFrom(IPAddress address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = address;
                return following(context);
            });
            next(app);
        };
    }

    [Theory]
    [InlineData("Auth:SigningKey", "")]
    [InlineData("Auth:SigningKey", "too-short")]
    [InlineData("TimeZone", "")]
    [InlineData("TimeZone", "Mars/Olympus")]
    [InlineData("Proxy:Networks:0", "nginx")]
    public void BadSettings_StopTheStart(string key, string value)
    {
        using var api = fixture.CreateApi(settings: (key, value));

        Assert.ThrowsAny<Exception>(() => api.CreateClient());
    }
}
