using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Starter.IntegrationTests;

[Collection(ApiCollection.Name)]
public class UserTests(ApiFixture fixture)
{
    private const string NewPassword = "another-password";

    private readonly string _username = $"u{Guid.NewGuid():N}"[..16];

    [Fact]
    public async Task Create_LetsThePersonSignIn_WithTheirRole()
    {
        var admin = await fixture.SignedInAsync();

        var response = await PostAsync(admin, new { username = $" {_username} ", name = "Sara", role = "viewer", password = ApiFixture.Password });

        var created = await response.ReadAsync(HttpStatusCode.Created);
        Assert.Equal(["id", "username", "name", "role", "isActive", "createdAt"], created.Select(field => field.Key));
        var found = await admin.GetAsync(response.Headers.Location);
        Assert.Equal(created.ToJsonString(), (await found.ReadAsync(HttpStatusCode.OK)).ToJsonString());
        Assert.Equal(response.Headers.ETag, found.Headers.ETag);
        var session = await fixture.Api.CreateClient().SignInAsync(_username);
        Assert.Equal("""["viewer"]""", session["roles"]!.ToJsonString());
    }

    [Theory]
    [InlineData("""{ "name": "N", "role": "viewer", "password": "long-enough-1" }""", "username")]
    [InlineData("""{ "username": "a\u0000b", "name": "N", "role": "viewer", "password": "long-enough-1" }""", "username")]
    [InlineData("""{ "username": "x", "name": " ", "role": "viewer", "password": "long-enough-1" }""", "name")]
    [InlineData("""{ "username": "x", "name": "N", "role": "boss", "password": "long-enough-1" }""", "role")]
    [InlineData("""{ "username": "x", "name": "N", "role": "viewer", "password": "short" }""", "password")]
    public async Task Create_RefusesABadBody_AndBlamesTheField(string body, string field)
    {
        var admin = await fixture.SignedInAsync();

        var response = await admin.PostAsync("/v1/users", new StringContent(body, MediaTypeHeaderValue.Parse("application/json")));

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", field);
    }

    [Fact]
    public async Task Create_RefusesATakenUsername_IgnoringCase()
    {
        var admin = await fixture.SignedInAsync();
        await CreateAsync(admin);

        var again = await PostAsync(admin, new { username = _username.ToUpperInvariant(), name = "Again", role = "viewer", password = NewPassword });

        await again.AssertProblemAsync(HttpStatusCode.Conflict, "USERNAME_TAKEN", "username");
    }

    [Fact]
    public async Task List_FindsByNameRoleAndState()
    {
        var admin = await fixture.SignedInAsync();
        var id = await CreateAsync(admin);

        Assert.Equal([id], await IdsAsync(admin, $"q={_username.ToUpperInvariant()}&role=viewer&isActive=true"));
        Assert.Empty(await IdsAsync(admin, $"q={_username}&role=admin"));
        Assert.Empty(await IdsAsync(admin, $"q={_username}&isActive=false"));
        await (await admin.GetAsync("/v1/users?role=boss")).AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "role");
        await (await admin.GetAsync("/v1/users?q=a%00b")).AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "q");
    }

    [Theory]
    [InlineData("admin", true)]
    [InlineData("viewer", false)]
    public async Task ChangedAccess_EndsTheSessions(string role, bool isActive)
    {
        var admin = await fixture.SignedInAsync();
        var id = await CreateAsync(admin);
        var refreshToken = await RefreshTokenAsync();

        Assert.Equal(HttpStatusCode.OK, (await PutAsync(admin, id, role, isActive)).StatusCode);

        await AssertEndedAsync(refreshToken);
        var signIn = await admin.PostAsJsonAsync("/v1/auth/login", new { username = _username, password = ApiFixture.Password });
        Assert.Equal(isActive ? HttpStatusCode.OK : HttpStatusCode.Unauthorized, signIn.StatusCode);
    }

    [Fact]
    public async Task ANewName_KeepsTheSessions()
    {
        var admin = await fixture.SignedInAsync();
        var id = await CreateAsync(admin);
        var refreshToken = await RefreshTokenAsync();

        var changed = await (await PutAsync(admin, id, "viewer", true, "New name")).ReadAsync(HttpStatusCode.OK);

        Assert.Equal("New name", changed["name"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/v1/auth/refresh", new { refreshToken })).StatusCode);
    }

    [Fact]
    public async Task Update_RefusesAnOldVersion_AMissingStateAndAnUnknownId()
    {
        var admin = await fixture.SignedInAsync();
        var id = await CreateAsync(admin);
        var tag = (await admin.GetAsync($"/v1/users/{id}")).Headers.ETag!;
        await PutAsync(admin, id, "viewer", true, "First");
        var late = new HttpRequestMessage(HttpMethod.Put, $"/v1/users/{id}")
        {
            Content = JsonContent.Create(new { name = "Second", role = "viewer", isActive = true }),
        };
        late.Headers.IfMatch.Add(tag);

        await (await admin.SendAsync(late)).AssertProblemAsync(HttpStatusCode.PreconditionFailed, "STALE_VERSION");
        await (await admin.PutAsJsonAsync($"/v1/users/{id}", new { name = "N", role = "viewer" }))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", "isActive");
        await (await PutAsync(admin, Guid.NewGuid().ToString(), "viewer", true)).AssertProblemAsync(HttpStatusCode.NotFound, "USER_NOT_FOUND");
    }

    [Fact]
    public async Task OnesOwnAccessAndPassword_AreNotChangedHere()
    {
        var admin = await fixture.SignedInAsync();
        var me = (await (await admin.GetAsync("/v1/me")).ReadAsync(HttpStatusCode.OK))["userId"]!.GetValue<string>();

        await (await PutAsync(admin, me, "viewer", true)).AssertProblemAsync(HttpStatusCode.Conflict, "CANNOT_CHANGE_OWN_ACCESS");
        await (await PutAsync(admin, me, "admin", false)).AssertProblemAsync(HttpStatusCode.Conflict, "CANNOT_CHANGE_OWN_ACCESS");
        await (await ResetAsync(admin, me)).AssertProblemAsync(HttpStatusCode.Conflict, "CANNOT_RESET_OWN_PASSWORD");

        Assert.Equal(HttpStatusCode.OK, (await PutAsync(admin, me, "admin", true, "admin")).StatusCode);
        await fixture.SignedInAsync();
    }

    [Fact]
    public async Task ResetPassword_ReplacesIt_AndEndsTheSessions()
    {
        var admin = await fixture.SignedInAsync();
        var id = await CreateAsync(admin);
        var refreshToken = await RefreshTokenAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(admin, id)).StatusCode);

        await AssertEndedAsync(refreshToken);
        await fixture.Api.CreateClient().SignInAsync(_username, NewPassword);
        await (await admin.PostAsJsonAsync("/v1/auth/login", new { username = _username, password = ApiFixture.Password }))
            .AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task AnAdministratorWhoLostTheRole_CannotUseTheTokenStillInHand()
    {
        var admin = await fixture.SignedInAsync();
        var id = await CreateAsync(admin, "admin");
        var former = await fixture.SignedInAsync(_username);
        await PutAsync(admin, id, "viewer", true);

        var created = await PostAsync(former, new { username = $"{_username}x", name = "Back door", role = "admin", password = NewPassword });

        await created.AssertProblemAsync(HttpStatusCode.Unauthorized, "UNAUTHENTICATED");
        await (await PutAsync(former, id, "admin", true)).AssertProblemAsync(HttpStatusCode.Unauthorized, "UNAUTHENTICATED");
    }

    [Fact]
    public async Task TwoAdministrators_CannotStopEachOtherAtOnce()
    {
        var admin = await fixture.SignedInAsync();
        for (var round = 0; round < 8; round++)
        {
            string[] names = [$"{_username}a{round}", $"{_username}b{round}"];
            var ids = new[] { await CreateAsync(admin, "admin", names[0]), await CreateAsync(admin, "admin", names[1]) };
            var clients = new[] { await fixture.SignedInAsync(names[0]), await fixture.SignedInAsync(names[1]) };

            var answers = await Task.WhenAll(PutAsync(clients[0], ids[1], "admin", false), PutAsync(clients[1], ids[0], "admin", false));

            Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Unauthorized], answers.Select(answer => answer.StatusCode).Order());
        }
    }

    [Fact]
    public async Task AViewer_SeesAndChangesNobody()
    {
        var viewer = await fixture.SignedInAsync(ApiFixture.ViewerUsername);

        await (await viewer.GetAsync("/v1/users")).AssertProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
        await (await PostAsync(viewer, new { })).AssertProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
        await (await PutAsync(viewer, Guid.NewGuid().ToString(), "admin", true)).AssertProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
        await (await ResetAsync(viewer, Guid.NewGuid().ToString())).AssertProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, object body) => client.PostAsJsonAsync("/v1/users", body);

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string id, string role, bool isActive, string name = "Sara") =>
        client.PutAsJsonAsync($"/v1/users/{id}", new { name, role, isActive });

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, string id) =>
        client.PostAsJsonAsync($"/v1/users/{id}/reset-password", new { newPassword = NewPassword });

    private static async Task<string[]> IdsAsync(HttpClient client, string query)
    {
        var page = await (await client.GetAsync($"/v1/users?{query}")).ReadAsync(HttpStatusCode.OK);
        return [.. page["items"]!.AsArray().Select((JsonNode? row) => row!["id"]!.GetValue<string>())];
    }

    private async Task<string> CreateAsync(HttpClient admin, string role = "viewer", string? username = null)
    {
        var response = await PostAsync(admin, new { username = username ?? _username, name = "Sara", role, password = ApiFixture.Password });
        return (await response.ReadAsync(HttpStatusCode.Created))["id"]!.GetValue<string>();
    }

    private async Task<string> RefreshTokenAsync() =>
        (await fixture.Api.CreateClient().SignInAsync(_username))["refreshToken"]!.GetValue<string>();

    private async Task AssertEndedAsync(string refreshToken) =>
        await (await fixture.Api.CreateClient().PostAsJsonAsync("/v1/auth/refresh", new { refreshToken }))
            .AssertProblemAsync(HttpStatusCode.Unauthorized, "INVALID_REFRESH_TOKEN");
}
