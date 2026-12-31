using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Factories;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class FactoriesIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public FactoriesIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_fac_int_{Guid.NewGuid():N}");
        _client = factory.WithWebHostBuilder(b => b.UseSetting("Storage:RootPath", _tempDbPath)).CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task Demo_Factories_Are_Seeded_And_Full_Factory_Version_Flow_Works()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("muhendis@dfs.local", "Demo123!"));
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var initialList = await _client.GetFromJsonAsync<List<FactoryDto>>("/api/factories", JsonOpts);
        initialList.Should().HaveCount(2);

        var createResp = await _client.PostAsJsonAsync("/api/factories", new CreateFactoryRequest(
            "FAB-03", "Elektronik Kart Tesisi", "SMT Hatları", "Ankara", "Elektronik", 95, 60));
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<FactoryDto>(JsonOpts);
        created!.Code.Should().Be("FAB-03");

        var verResp = await _client.PostAsJsonAsync($"/api/factories/{created.Id}/versions",
            new CreateFactoryVersionRequest("v1.1", "Yeni SMT hattı", false));
        verResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var v2 = await verResp.Content.ReadFromJsonAsync<FactoryVersionDto>(JsonOpts);

        var lockResp = await _client.PostAsync($"/api/factories/{created.Id}/versions/{v2!.Id}/lock", null);
        lockResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var locked = await lockResp.Content.ReadFromJsonAsync<FactoryVersionDto>(JsonOpts);
        locked!.IsLocked.Should().BeTrue();

        var delResp = await _client.DeleteAsync($"/api/factories/{created.Id}");
        delResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
