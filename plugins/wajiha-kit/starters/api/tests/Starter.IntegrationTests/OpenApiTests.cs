using System.Runtime.CompilerServices;

namespace Starter.IntegrationTests;

/// <summary>
/// <c>docs/api/openapi.json</c> is what the frontend is built from, so it must say what the API does now.
/// Write it again with <c>UPDATE_OPENAPI=1 dotnet test tests/Starter.IntegrationTests --filter OpenApiTests</c>.
/// </summary>
[Collection(ApiCollection.Name)]
public class OpenApiTests(ApiFixture fixture)
{
    [Fact]
    public async Task CommittedDocument_IsWhatTheApiServes()
    {
        var served = Normalize(await fixture.Api.CreateClient().GetStringAsync("/openapi/v1.json"));
        var path = Path.Combine(RepositoryRoot(), "docs", "api", "openapi.json");
        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") is "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, served);
        }

        Assert.Equal(Normalize(await File.ReadAllTextAsync(path)), served);
    }

    private static string Normalize(string json) => json.ReplaceLineEndings("\n").TrimEnd() + "\n";

    private static string RepositoryRoot([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", ".."));
}
