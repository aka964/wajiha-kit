using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Starter.IntegrationTests;

/// <summary>Each test searches for its own mark, so tests share one table without seeing each other's rows.</summary>
[Collection(ApiCollection.Name)]
public class SupplierTests(ApiFixture fixture)
{
    private readonly string _mark = Guid.NewGuid().ToString("N")[..12];

    [Fact]
    public async Task Create_AnswersTheRecord_AndWhereItIs()
    {
        var client = await fixture.SignedInAsync();

        var response = await client.PostAsJsonAsync("/v1/suppliers", new { code = $" {_mark} ", name = "ورق الأفق", contactName = "", phone = "123" });

        var created = await response.ReadAsync(HttpStatusCode.Created);
        Assert.Equal(
            ["id", "code", "name", "contactName", "phone", "email", "address", "taxNumber", "notes", "isActive", "createdAt", "updatedAt"],
            created.Select(field => field.Key));
        Assert.Equal(_mark, created["code"]!.GetValue<string>());
        Assert.Null(created["contactName"]);
        Assert.True(created["isActive"]!.GetValue<bool>());
        var found = await client.GetAsync(response.Headers.Location);
        Assert.Equal(created.ToJsonString(), (await found.ReadAsync(HttpStatusCode.OK)).ToJsonString());
        Assert.Equal(response.Headers.ETag, found.Headers.ETag);
    }

    [Theory]
    [InlineData("""{ "name": "Paper" }""", "code")]
    [InlineData("""{ "code": "  ", "name": "Paper" }""", "code")]
    [InlineData("""{ "code": null, "name": "Paper" }""", "code")]
    [InlineData("""{ "code": "0123456789012345678901234567890", "name": "Paper" }""", "code")]
    [InlineData("""{ "code": "A", "name": "Paper", "email": "nobody" }""", "email")]
    [InlineData("""{ "code": "A", "name": "Paper", "isActive": "yes" }""", "isActive")]
    public async Task Create_RefusesABadBody_AndBlamesTheField(string body, string field)
    {
        var client = await fixture.SignedInAsync();

        var response = await client.PostAsync("/v1/suppliers", new StringContent(body, MediaTypeHeaderValue.Parse("application/json")));

        var problem = await response.AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", field);
        Assert.DoesNotContain("System.", problem.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_ExplainsInTheLanguageOfTheRequest()
    {
        var client = await fixture.SignedInAsync();
        client.DefaultRequestHeaders.Add("Accept-Language", "ar");

        var response = await client.PostAsJsonAsync("/v1/suppliers", new { code = "", name = new string('x', 256), email = "nobody" });

        Assert.Equal(
            "code: هذا الحقل مطلوب. | name: يجب ألا يتجاوز 255 حرفاً. | email: أدخل بريداً إلكترونياً صحيحاً.",
            string.Join(" | ", (await response.ReadAsync(HttpStatusCode.BadRequest))["errors"]!.AsObject()
                .Select(error => $"{error.Key}: {error.Value![0]}")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    public async Task Create_RefusesABodyThatIsNotJson(string body)
    {
        var client = await fixture.SignedInAsync();

        var response = await client.PostAsync("/v1/suppliers", new StringContent(body, MediaTypeHeaderValue.Parse("application/json")));

        Assert.Equal("VALIDATION_FAILED", (await response.ReadAsync(HttpStatusCode.BadRequest))["code"]!.GetValue<string>());
    }

    [Fact]
    public async Task Create_RefusesATakenCode_IgnoringCase()
    {
        var client = await fixture.SignedInAsync();
        await AddAsync(client, $"a{_mark}");

        var response = await client.PostAsJsonAsync("/v1/suppliers", new { code = $"A{_mark}", name = "Another" });

        await response.AssertProblemAsync(HttpStatusCode.Conflict, "SUPPLIER_CODE_TAKEN", "code");
    }

    [Fact]
    public async Task Create_SameCodeAtOnce_LetsOneIn()
    {
        var client = await fixture.SignedInAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => client.PostAsJsonAsync("/v1/suppliers", new { code = _mark, name = "Paper" })));

        Assert.Equal(1, answers.Count(answer => answer.StatusCode is HttpStatusCode.Created));
        Assert.Equal(4, answers.Count(answer => answer.StatusCode is HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Update_ReplacesEveryField()
    {
        var client = await fixture.SignedInAsync();
        var (id, tag) = await AddAsync(client, _mark, phone: "123");

        var response = await PutAsync(client, id, new { code = _mark, name = "Renamed", isActive = false }, tag);

        var updated = await response.ReadAsync(HttpStatusCode.OK);
        Assert.Equal("Renamed", updated["name"]!.GetValue<string>());
        Assert.Null(updated["phone"]);
        Assert.False(updated["isActive"]!.GetValue<bool>());
        Assert.NotEqual(tag, response.Headers.ETag);
    }

    [Fact]
    public async Task Update_WithAnOldVersion_ChangesNothing()
    {
        var client = await fixture.SignedInAsync();
        var (id, tag) = await AddAsync(client, _mark);
        await PutAsync(client, id, new { code = _mark, name = "First" }, tag);

        var second = await PutAsync(client, id, new { code = _mark, name = "Second" }, tag);

        await second.AssertProblemAsync(HttpStatusCode.PreconditionFailed, "STALE_VERSION");
        Assert.Equal("First", (await (await client.GetAsync($"/v1/suppliers/{id}")).ReadAsync(HttpStatusCode.OK))["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task Update_AtOnceWithTheSameVersion_LetsOneIn()
    {
        var client = await fixture.SignedInAsync();
        var (id, tag) = await AddAsync(client, _mark);

        var answers = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(turn => PutAsync(client, id, new { code = _mark, name = $"Name {turn}" }, tag)));

        Assert.Equal(1, answers.Count(answer => answer.StatusCode is HttpStatusCode.OK));
        Assert.Equal(4, answers.Count(answer => answer.StatusCode is HttpStatusCode.PreconditionFailed));
    }

    [Fact]
    public async Task Update_WithoutAVersion_Saves()
    {
        var client = await fixture.SignedInAsync();
        var (id, _) = await AddAsync(client, _mark);

        Assert.Equal(HttpStatusCode.OK, (await PutAsync(client, id, new { code = _mark, name = "Renamed" })).StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesIt()
    {
        var client = await fixture.SignedInAsync();
        var (id, _) = await AddAsync(client, _mark);

        var first = await client.DeleteAsync($"/v1/suppliers/{id}");
        var second = await client.DeleteAsync($"/v1/suppliers/{id}");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        await second.AssertProblemAsync(HttpStatusCode.NotFound, "SUPPLIER_NOT_FOUND");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task UnknownId_Is404(string method)
    {
        var client = await fixture.SignedInAsync();
        var request = new HttpRequestMessage(new HttpMethod(method), $"/v1/suppliers/{Guid.NewGuid()}")
        {
            Content = method is "PUT" ? JsonContent.Create(new { code = _mark, name = "Paper" }) : null,
        };

        await (await client.SendAsync(request)).AssertProblemAsync(HttpStatusCode.NotFound, "SUPPLIER_NOT_FOUND");
    }

    [Fact]
    public async Task Viewer_ReadsButChangesNothing()
    {
        var (id, _) = await AddAsync(await fixture.SignedInAsync(), _mark);
        var viewer = await fixture.SignedInAsync(ApiFixture.ViewerUsername);

        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync($"/v1/suppliers/{id}")).StatusCode);
        foreach (var refused in new[]
        {
            await viewer.PostAsJsonAsync("/v1/suppliers", new { code = "X", name = "X" }),
            await PutAsync(viewer, id, new { code = "X", name = "X" }),
            await viewer.DeleteAsync($"/v1/suppliers/{id}"),
        })
        {
            await refused.AssertProblemAsync(HttpStatusCode.Forbidden, "FORBIDDEN");
        }
    }

    [Fact]
    public async Task List_PagesInAStableOrder()
    {
        var client = await fixture.SignedInAsync();
        for (var row = 0; row < 5; row++)
        {
            await AddAsync(client, $"{_mark}-{row}", name: $"Same {_mark}");
        }

        var seen = new List<string>();
        for (var page = 1; page <= 3; page++)
        {
            var answer = await ListAsync(client, $"q={_mark}&page={page}&pageSize=2");
            Assert.Equal(["items", "total", "page", "pageSize"], answer.Select(field => field.Key));
            Assert.Equal((5, page, 2), (answer["total"]!.GetValue<int>(), answer["page"]!.GetValue<int>(), answer["pageSize"]!.GetValue<int>()));
            seen.AddRange(CodesOf(answer));
        }

        Assert.Equal(5, seen.Distinct().Count());
    }

    [Fact]
    public async Task List_PastTheEnd_IsEmptyWithTheRealTotal()
    {
        var client = await fixture.SignedInAsync();
        await AddAsync(client, _mark);

        var answer = await ListAsync(client, $"q={_mark}&page=1000000&pageSize=100");

        Assert.Empty(answer["items"]!.AsArray());
        Assert.Equal(1, answer["total"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("code,asc", "a,b,c")]
    [InlineData("code,desc", "c,b,a")]
    [InlineData("name,asc", "c,b,a")]
    [InlineData("createdAt,desc", "c,b,a")]
    [InlineData("updatedAt,asc", "a,b,c")]
    public async Task List_Sorts(string sort, string expected)
    {
        var client = await fixture.SignedInAsync();
        await AddAsync(client, $"{_mark}a", name: "3");
        await AddAsync(client, $"{_mark}b", name: "2");
        await AddAsync(client, $"{_mark}c", name: "1");

        var answer = await ListAsync(client, $"q={_mark}&sort={sort}");

        Assert.Equal(expected.Split(',').Select(last => _mark + last), CodesOf(answer));
    }

    [Fact]
    public async Task List_FiltersByState()
    {
        var client = await fixture.SignedInAsync();
        await AddAsync(client, $"{_mark}-on");
        await AddAsync(client, $"{_mark}-off", isActive: false);

        Assert.Equal([$"{_mark}-on"], CodesOf(await ListAsync(client, $"q={_mark}&isActive=true")));
        Assert.Equal([$"{_mark}-off"], CodesOf(await ListAsync(client, $"q={_mark}&isActive=false")));
    }

    [Theory]
    [InlineData("%25", 1)]
    [InlineData("_", 0)]
    [InlineData("PERCENT", 1)]
    [InlineData("%5C", 0)]
    public async Task List_SearchesForWhatWasTyped(string typed, int expected)
    {
        var client = await fixture.SignedInAsync();
        await AddAsync(client, _mark, name: $"{_mark} 100% percent");

        Assert.Equal(expected, (await ListAsync(client, $"q={typed}"))["items"]!.AsArray().Count(row => row!["code"]!.GetValue<string>() == _mark));
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("page=abc", "page")]
    [InlineData("page=99999999999", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("sort=password,asc", "sort")]
    [InlineData("sort=name", "sort")]
    [InlineData("isActive=maybe", "isActive")]
    [InlineData("q=01234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890", "q")]
    public async Task List_RefusesABadParameter_AndBlamesIt(string query, string field)
    {
        var client = await fixture.SignedInAsync();

        await (await client.GetAsync($"/v1/suppliers?{query}")).AssertProblemAsync(HttpStatusCode.BadRequest, "VALIDATION_FAILED", field);
    }

    private static async Task<(string Id, EntityTagHeaderValue Tag)> AddAsync(
        HttpClient client, string code, string name = "Paper", string? phone = null, bool isActive = true)
    {
        var response = await client.PostAsJsonAsync("/v1/suppliers", new { code, name, phone, isActive });
        return ((await response.ReadAsync(HttpStatusCode.Created))["id"]!.GetValue<string>(), response.Headers.ETag!);
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string id, object body, EntityTagHeaderValue? tag = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/v1/suppliers/{id}") { Content = JsonContent.Create(body) };
        if (tag is not null)
        {
            request.Headers.IfMatch.Add(tag);
        }

        return client.SendAsync(request);
    }

    private static async Task<JsonObject> ListAsync(HttpClient client, string query) =>
        await (await client.GetAsync($"/v1/suppliers?{query}")).ReadAsync(HttpStatusCode.OK);

    private static IEnumerable<string> CodesOf(JsonObject page) =>
        page["items"]!.AsArray().Select(row => row!["code"]!.GetValue<string>());
}
