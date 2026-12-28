using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Starter.IntegrationTests;

/// <summary>What every page of the frontend asks for, whatever the project is about.</summary>
[Collection(ApiCollection.Name)]
public class ShellTests(ApiFixture fixture)
{
    private readonly string _mark = Guid.NewGuid().ToString("N")[..10];

    [Fact]
    public async Task AuditLog_TellsWhoChangedWhichField()
    {
        var admin = await fixture.SignedInAsync();
        var me = (await GetAsync(admin, "/v1/me"))["userId"]!.GetValue<string>();
        var id = await AddSupplierAsync(admin);
        await PutSupplierAsync(admin, id, phone: "123");
        await PutSupplierAsync(admin, id, phone: "123");
        await admin.DeleteAsync($"/v1/suppliers/{id}");

        var log = await GetAsync(admin, $"/v1/audit-log?entity=SUPPLIER&entityId={id}");

        var rows = log["items"]!.AsArray();
        Assert.Equal(["DELETE", "UPDATE", "CREATE"], rows.Select((JsonNode? row) => row!["action"]!.GetValue<string>()));
        Assert.All(rows, row => Assert.Equal(me, row!["changedBy"]!.GetValue<string>()));
        Assert.Equal("""[{"field":"phone","oldValue":null,"newValue":"123"}]""", rows[1]!["changes"]!.ToJsonString());
        Assert.Contains("\"field\":\"isActive\",\"oldValue\":null,\"newValue\":true", rows[2]!["changes"]!.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuditLog_NeverHoldsAPassword()
    {
        var admin = await fixture.SignedInAsync();
        var id = await AddUserAsync(admin, "viewer");
        await admin.PostAsJsonAsync($"/v1/users/{id}/reset-password", new { newPassword = "another-password" });

        var log = await GetAsync(admin, $"/v1/audit-log?entity=USER&entityId={id}");

        Assert.Equal(2, log["total"]!.GetValue<int>());
        Assert.Equal("""[{"field":"passwordHash","oldValue":"***","newValue":"*****"}]""", log["items"]![0]!["changes"]!.ToJsonString());
    }

    [Fact]
    public async Task AuditLog_IsNotForEveryone()
    {
        var viewer = await fixture.SignedInAsync(ApiFixture.ViewerUsername);

        await (await viewer.GetAsync("/v1/audit-log")).AssertProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
    }

    [Fact]
    public async Task Overview_CountsWhatHappened()
    {
        var admin = await fixture.SignedInAsync();
        var before = await GetAsync(admin, "/v1/overview/summary");
        var id = await AddSupplierAsync(admin);
        await PutSupplierAsync(admin, id, phone: "1");

        var summary = await GetAsync(admin, "/v1/overview/summary");
        var activity = await GetAsync(admin, "/v1/overview/activity?days=7");
        var recent = JsonNode.Parse(await admin.GetStringAsync("/v1/overview/recent?limit=1"))!.AsArray();

        var card = summary["suppliers"]!;
        Assert.Equal(before["suppliers"]!["value"]!.GetValue<int>() + 1, card["value"]!.GetValue<int>());
        Assert.Equal(12, card["trend"]!.AsArray().Count);
        Assert.Equal(card["value"]!.GetValue<int>(), card["trend"]![11]!.GetValue<int>());
        Assert.Equal(0, card["previousValue"]!.GetValue<int>());
        var days = activity["days"]!.AsArray();
        Assert.Equal(7, days.Count);
        Assert.Equal(DateTime.UtcNow.ToString("yyyy-MM-dd", null), days[6]!["date"]!.GetValue<string>());
        Assert.True(days[6]!["created"]!.GetValue<int>() >= 1);
        Assert.True(days[6]!["updated"]!.GetValue<int>() >= 1);
        var latest = Assert.Single(recent)!;
        Assert.Equal(("supplier", id, "updated"), (latest["resource"]!.GetValue<string>(), latest["recordId"]!.GetValue<string>(), latest["action"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData("/v1/overview/activity?days=1", "days")]
    [InlineData("/v1/overview/recent?limit=21", "limit")]
    [InlineData("/v1/search?q=a&limit=0", "limit")]
    [InlineData("/v1/search", "q")]
    [InlineData("/v1/search?q=a%00b", "q")]
    public async Task BadQueries_BlameTheField(string path, string field)
    {
        var admin = await fixture.SignedInAsync();

        await (await admin.GetAsync(path)).AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", field);
    }

    [Fact]
    public async Task Search_FindsEachKind_AndOnlyWhatTheCallerMayRead()
    {
        var admin = await fixture.SignedInAsync();
        await AddSupplierAsync(admin);
        await AddUserAsync(admin, "viewer");
        var viewer = await fixture.SignedInAsync(ApiFixture.ViewerUsername);

        var forAdmin = await GetAsync(admin, $"/v1/search?q={_mark.ToUpperInvariant()}");
        var forViewer = await GetAsync(viewer, $"/v1/search?q={_mark}");

        Assert.Equal($"S-{_mark}", Assert.Single(forAdmin["suppliers"]!.AsArray())!["code"]!.GetValue<string>());
        Assert.Equal($"u-{_mark}", Assert.Single(forAdmin["users"]!.AsArray())!["code"]!.GetValue<string>());
        Assert.Single(forViewer["suppliers"]!.AsArray());
        Assert.Empty(forViewer["users"]!.AsArray());
    }

    [Fact]
    public async Task Directory_GivesNames_AndNothingElse()
    {
        var admin = await fixture.SignedInAsync();
        var id = await AddUserAsync(admin, "viewer");
        var viewer = await fixture.SignedInAsync(ApiFixture.ViewerUsername);
        await admin.PutAsJsonAsync($"/v1/users/{id}", new { name = $"Person {_mark}", role = "viewer", isActive = false });

        var resolved = await viewer.PostAsJsonAsync("/v1/directory/resolve", new { userIds = new[] { id, Guid.NewGuid().ToString() } });
        var toChoose = await viewer.GetStringAsync($"/v1/directory/search?kind=USER&q={_mark}");

        var entry = Assert.Single(JsonNode.Parse(await resolved.Content.ReadAsStringAsync())!.AsArray())!.AsObject();
        Assert.Equal(["id", "name", "subtitle"], entry.Select(field => field.Key));
        Assert.Equal($"Person {_mark}", entry["name"]!.GetValue<string>());
        Assert.Equal("[]", toChoose);
    }

    [Fact]
    public async Task StoppedSupplier_TellsTheOtherAdministrators_InTheirLanguage()
    {
        var admin = await fixture.SignedInAsync();
        await AddUserAsync(admin, "admin");
        var other = await fixture.SignedInAsync($"u-{_mark}");
        var id = await AddSupplierAsync(admin);
        await PutSupplierAsync(admin, id, isActive: false);
        await PutSupplierAsync(admin, id, isActive: false);

        other.DefaultRequestHeaders.Add("Accept-Language", "ar");
        var page = await GetAsync(other, "/v1/notifications");

        Assert.Equal(1, page["unreadCount"]!.GetValue<int>());
        var notice = Assert.Single(page["items"]!.AsArray())!;
        Assert.Equal("أُوقف مورد", notice["title"]!.GetValue<string>());
        Assert.Contains(_mark, notice["message"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(("SUPPLIER", id), (notice["entityType"]!.GetValue<string>(), notice["entityId"]!.GetValue<string>()));
        Assert.DoesNotContain(id, await admin.GetStringAsync("/v1/notifications?pageSize=100"), StringComparison.Ordinal);

        var read = $"/v1/notifications/{notice["id"]}/read";
        await (await admin.PostAsync(read, null)).AssertProblemAsync(HttpStatusCode.NotFound, "NOTIFICATION_NOT_FOUND");
        Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsync(read, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await other.PostAsync(read, null)).StatusCode);
        Assert.Equal(0, (await GetAsync(other, "/v1/notifications"))["unreadCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task ResetPassword_TellsThePerson()
    {
        var admin = await fixture.SignedInAsync();
        var id = await AddUserAsync(admin, "viewer");
        await admin.PostAsJsonAsync($"/v1/users/{id}/reset-password", new { newPassword = "another-password" });
        var client = fixture.Api.CreateClient();
        var session = await client.SignInAsync($"u-{_mark}", "another-password");
        client.DefaultRequestHeaders.Authorization = new("Bearer", session["accessToken"]!.GetValue<string>());

        var page = await GetAsync(client, "/v1/notifications");

        Assert.Equal("Your password was reset", Assert.Single(page["items"]!.AsArray())!["title"]!.GetValue<string>());
    }

    [Fact]
    public async Task Workspace_IsNamed()
    {
        var viewer = await fixture.SignedInAsync(ApiFixture.ViewerUsername);

        Assert.Equal("""{"name":"Starter","code":null}""", (await GetAsync(viewer, "/v1/workspace")).ToJsonString());
    }

    private static async Task<JsonObject> GetAsync(HttpClient client, string path) =>
        await (await client.GetAsync(path)).ReadAsync(HttpStatusCode.OK);

    private async Task<string> AddSupplierAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/v1/suppliers", new { code = $"S-{_mark}", name = $"Supplier {_mark}" });
        return (await response.ReadAsync(HttpStatusCode.Created))["id"]!.GetValue<string>();
    }

    private async Task PutSupplierAsync(HttpClient admin, string id, string? phone = null, bool isActive = true) =>
        await (await admin.PutAsJsonAsync($"/v1/suppliers/{id}", new { code = $"S-{_mark}", name = $"Supplier {_mark}", phone, isActive }))
            .ReadAsync(HttpStatusCode.OK);

    private async Task<string> AddUserAsync(HttpClient admin, string role)
    {
        var response = await admin.PostAsJsonAsync(
            "/v1/users", new { username = $"u-{_mark}", name = $"Person {_mark}", role, password = ApiFixture.Password });
        return (await response.ReadAsync(HttpStatusCode.Created))["id"]!.GetValue<string>();
    }
}
