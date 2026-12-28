using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Starter.Application.Auth;
using Starter.Domain.Users;
using Starter.Infrastructure.Persistence;

namespace Starter.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFixture fixture)
{
    [Fact]
    public async Task SignIn_AnswersWhatTheFrontendReads()
    {
        var session = await fixture.Api.CreateClient().SignInAsync("  ADMIN ");

        Assert.Equal(["accessToken", "refreshToken", "user", "roles", "permissions"], session.Select(field => field.Key));
        Assert.Equal(["id", "username", "name"], session["user"]!.AsObject().Select(field => field.Key));
        Assert.Equal("""["admin"]""", session["roles"]!.ToJsonString());
        Assert.Contains("supplier:delete", session["permissions"]!.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Me_IsTheSignedInUser()
    {
        var client = await fixture.SignedInAsync(ApiFixture.ViewerUsername);

        var me = await (await client.GetAsync("/v1/me")).ReadAsync(HttpStatusCode.OK);

        Assert.Equal("viewer", me["username"]!.GetValue<string>());
        Assert.Equal("""["supplier:read"]""", me["permissions"]!.ToJsonString());
    }

    [Fact]
    public async Task Me_CanBeRenamed_AndNothingElse()
    {
        var username = await AddUserAsync();
        var client = await fixture.SignedInAsync(username);

        var renamed = await (await client.PutAsJsonAsync("/v1/me", new { displayName = " Sara ", role = "admin" })).ReadAsync(HttpStatusCode.OK);

        Assert.Equal("Sara", renamed["displayName"]!.GetValue<string>());
        Assert.Equal("""["viewer"]""", renamed["roles"]!.ToJsonString());
        await (await client.PutAsJsonAsync("/v1/me", new { displayName = " " })).AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "displayName");
    }

    [Theory]
    [InlineData(ApiFixture.ViewerUsername, "wrong-password")]
    [InlineData("nobody", ApiFixture.Password)]
    public async Task SignIn_RefusesAWrongPasswordAndAnUnknownUserTheSameWay(string username, string password)
    {
        var response = await fixture.Api.CreateClient().PostAsJsonAsync("/v1/auth/login", new { username, password });

        await response.AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task SignIn_RefusesACharacterTheDatabaseCannotHold()
    {
        var response = await fixture.Api.CreateClient().PostAsJsonAsync("/v1/auth/login", new { username = "a\0b", password = "x" });

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "username");
    }

    [Fact]
    public async Task SignIn_NeedsBothFields()
    {
        var response = await fixture.Api.CreateClient().PostAsJsonAsync("/v1/auth/login", new { username = "admin" });

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "password");
    }

    [Fact]
    public async Task SignIn_PausesAnAccountAfterFiveWrongPasswords()
    {
        var username = await AddUserAsync();
        var client = fixture.Api.CreateClient();
        await Task.WhenAll(Enumerable.Range(0, User.MaxFailedSignIns)
            .Select(_ => client.PostAsJsonAsync("/v1/auth/login", new { username, password = "wrong-password" })));

        var paused = await client.PostAsJsonAsync("/v1/auth/login", new { username, password = ApiFixture.Password });

        await paused.AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");
        await using var later = fixture.CreateApi(User.LockDuration);
        await later.CreateClient().SignInAsync(username);
    }

    [Fact]
    public async Task ExpiredAccessToken_Is401()
    {
        await using var earlier = fixture.CreateApi(TimeSpan.FromMinutes(-16));
        var session = await earlier.CreateClient().SignInAsync(ApiFixture.AdminUsername);
        var client = fixture.Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session["accessToken"]!.GetValue<string>());

        await (await client.GetAsync("/v1/suppliers")).AssertProblemAsync(HttpStatusCode.Unauthorized, "UNAUTHENTICATED");
    }

    [Fact]
    public async Task Refresh_GivesANewPair_ThatWorks()
    {
        var client = fixture.Api.CreateClient();
        var session = await client.SignInAsync(ApiFixture.AdminUsername);

        var next = await (await RefreshAsync(client, session["refreshToken"]!.GetValue<string>())).ReadAsync(HttpStatusCode.OK);

        Assert.Equal(["accessToken", "refreshToken"], next.Select(field => field.Key));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", next["accessToken"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/v1/me")).StatusCode);
    }

    [Fact]
    public async Task Refresh_WithASpentToken_EndsTheSession()
    {
        var client = fixture.Api.CreateClient();
        var first = (await client.SignInAsync(ApiFixture.AdminUsername))["refreshToken"]!.GetValue<string>();
        var second = (await (await RefreshAsync(client, first)).ReadAsync(HttpStatusCode.OK))["refreshToken"]!.GetValue<string>();

        await (await RefreshAsync(client, first)).AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_REFRESH_TOKEN");

        await (await RefreshAsync(client, second)).AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task Refresh_TwiceAtOnce_LeavesNoSessionBehind()
    {
        var client = fixture.Api.CreateClient();
        for (var round = 0; round < 10; round++)
        {
            var token = (await client.SignInAsync(ApiFixture.AdminUsername))["refreshToken"]!.GetValue<string>();

            var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => RefreshAsync(client, token)));

            var winner = Assert.Single(answers, answer => answer.StatusCode is HttpStatusCode.OK);
            var issued = (await winner.ReadAsync(HttpStatusCode.OK))["refreshToken"]!.GetValue<string>();
            Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, issued)).StatusCode);
        }
    }

    [Fact]
    public async Task Refresh_WithAnExpiredToken_Is401()
    {
        await using var earlier = fixture.CreateApi(TimeSpan.FromDays(-14));
        var token = (await earlier.CreateClient().SignInAsync(ApiFixture.AdminUsername))["refreshToken"]!.GetValue<string>();

        await (await RefreshAsync(fixture.Api.CreateClient(), token)).AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_REFRESH_TOKEN");
    }

    [Theory]
    [InlineData("""{ "refreshToken": "never-issued" }""")]
    [InlineData("{}")]
    [InlineData("")]
    public async Task Refresh_WithoutAGoodToken_Is401(string body)
    {
        var content = body is "" ? null : new StringContent(body, MediaTypeHeaderValue.Parse("application/json"));

        var response = await fixture.Api.CreateClient().PostAsync("/v1/auth/refresh", content);

        await response.AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task SignOut_EndsTheSession_AndMayBeRepeated()
    {
        var client = fixture.Api.CreateClient();
        var refreshToken = (await client.SignInAsync(ApiFixture.AdminUsername))["refreshToken"]!.GetValue<string>();

        var first = await client.PostAsJsonAsync("/v1/auth/logout", new { refreshToken });
        var second = await client.PostAsJsonAsync("/v1/auth/logout", new { refreshToken });

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (first.StatusCode, second.StatusCode));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, refreshToken)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_EndsEverySession_AndTheOldPasswordStopsWorking()
    {
        const string NewPassword = "another-password";
        var username = await AddUserAsync();
        var client = fixture.Api.CreateClient();
        var session = await client.SignInAsync(username);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session["accessToken"]!.GetValue<string>());

        var wrong = await client.PostAsJsonAsync("/v1/auth/change-password", new { currentPassword = "wrong", newPassword = NewPassword });
        var tooShort = await client.PostAsJsonAsync("/v1/auth/change-password", new { currentPassword = ApiFixture.Password, newPassword = "short" });
        var changed = await client.PostAsJsonAsync("/v1/auth/change-password", new { currentPassword = ApiFixture.Password, newPassword = NewPassword });

        await wrong.AssertProblemAsync(HttpStatusCode.BadRequest, "WRONG_CURRENT_PASSWORD", "currentPassword");
        await tooShort.AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "newPassword");
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, session["refreshToken"]!.GetValue<string>())).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/v1/auth/login", new { username, password = ApiFixture.Password })).StatusCode);
        await client.SignInAsync(username, NewPassword);
    }

    [Fact]
    public async Task ChangePassword_WhileSigningInAndRefreshing_LeavesNoSessionBehind()
    {
        for (var round = 0; round < 8; round++)
        {
            var username = await AddUserAsync();
            var client = fixture.Api.CreateClient();
            var session = await client.SignInAsync(username);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session["accessToken"]!.GetValue<string>());
            var refresh = RefreshAsync(client, session["refreshToken"]!.GetValue<string>());
            var signIns = Enumerable.Range(0, 4)
                .Select(_ => client.PostAsJsonAsync("/v1/auth/login", new { username, password = ApiFixture.Password }))
                .ToArray();

            var changed = await client.PostAsJsonAsync(
                "/v1/auth/change-password", new { currentPassword = ApiFixture.Password, newPassword = "another-password" });

            Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
            foreach (var answer in await Task.WhenAll([refresh, .. signIns]))
            {
                if (answer.StatusCode is HttpStatusCode.OK)
                {
                    var issued = (await answer.ReadAsync(HttpStatusCode.OK))["refreshToken"]!.GetValue<string>();
                    Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, issued)).StatusCode);
                }
            }
        }
    }

    [Fact]
    public async Task CookieMode_KeepsTheRefreshTokenOutOfEveryBody()
    {
        await using var api = fixture.CreateApi(settings: ("Auth:RefreshTokenInCookie", "true"));
        var client = api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var signIn = await client.PostAsJsonAsync("/v1/auth/login", new { username = ApiFixture.AdminUsername, password = ApiFixture.Password });
        var refresh = await client.PostAsync("/v1/auth/refresh", null);
        var signOut = await client.PostAsync("/v1/auth/logout", null);
        var afterwards = await client.PostAsync("/v1/auth/refresh", null);

        var cookie = signIn.Headers.GetValues("Set-Cookie").Single();
        Assert.All(["httponly", "secure", "samesite=strict", "path=/v1/auth"], part => Assert.Contains(part, cookie, StringComparison.OrdinalIgnoreCase));
        Assert.False((await signIn.ReadAsync(HttpStatusCode.OK)).ContainsKey("refreshToken"));
        Assert.False((await refresh.ReadAsync(HttpStatusCode.OK)).ContainsKey("refreshToken"));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.Unauthorized), (signOut.StatusCode, afterwards.StatusCode));
    }

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/v1/auth/refresh", new { refreshToken });

    private async Task<string> AddUserAsync()
    {
        var username = $"user-{Guid.NewGuid():N}";
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(ApiFixture.Password);
        db.Users.Add(User.Register(username, "Test", Roles.Viewer, hash, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
        return username;
    }
}
