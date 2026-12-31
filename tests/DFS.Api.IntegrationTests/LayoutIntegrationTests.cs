using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Factories;
using DFS.Application.DTOs.Layouts;
using DFS.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class LayoutIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public LayoutIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_lay_int_{Guid.NewGuid():N}");
        _client = factory.WithWebHostBuilder(b => b.UseSetting("Storage:RootPath", _tempDbPath)).CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task Seeded_FAB01_Has_Starter_Layout_And_Can_Be_Updated()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("muhendis@dfs.local", "Demo123!"));
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var factories = await _client.GetFromJsonAsync<List<FactoryDto>>("/api/factories", JsonOpts);
        var fab01 = factories!.First(f => f.Code == "FAB-01");

        var layout = await _client.GetFromJsonAsync<FactoryLayoutDto>($"/api/factories/{fab01.Id}/layout", JsonOpts);
        layout!.Nodes.Should().HaveCount(6);
        layout.Connections.Should().HaveCount(5);

        var updatedNodes = layout.Nodes.Append(new LayoutNodeDto(
            Guid.NewGuid(), LayoutObjectType.MaintenanceArea, "BKM-01", "Bakım Atölyesi",
            370, 300, 100, 70, 0, null, null, null)).ToList();

        var saveResp = await _client.PutAsJsonAsync($"/api/factories/{fab01.Id}/layout", new SaveLayoutRequest(
            layout.FactoryVersionId, 1.0, updatedNodes, layout.Connections));
        saveResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var reloaded = await _client.GetFromJsonAsync<FactoryLayoutDto>($"/api/factories/{fab01.Id}/layout", JsonOpts);
        reloaded!.Nodes.Should().HaveCount(7);
    }
}
