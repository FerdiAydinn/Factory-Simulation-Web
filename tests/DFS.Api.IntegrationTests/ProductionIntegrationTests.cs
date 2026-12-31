using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Production;
using DFS.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class ProductionIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ProductionIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_prod_int_{Guid.NewGuid():N}");
        _client = factory.WithWebHostBuilder(b => b.UseSetting("Storage:RootPath", _tempDbPath)).CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task Machines_And_WorkCenters_Crud_Works_EndToEnd()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("muhendis@dfs.local", "Demo123!"));
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var templates = await _client.GetFromJsonAsync<List<MachineTemplateDto>>("/api/machines/templates", JsonOpts);
        templates.Should().NotBeEmpty();

        var mResp = await _client.PostAsJsonAsync("/api/machines", new SaveMachineRequest(
            null, "CNC-99", "Test CNC", MachineType.CNC, MachineState.Idle,
            40, null, 300, 1, 1, 3, 18, 500, 200, 30, 1.0, 250, null));
        mResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var machine = await mResp.Content.ReadFromJsonAsync<MachineDto>(JsonOpts);

        var wcResp = await _client.PostAsJsonAsync("/api/work-centers", new SaveWorkCenterRequest(
            null, "WC-99", "Test İş Merkezi", "Açıklama", 2, 1, 15, 15, 4, new[] { machine!.Id }, null, null));
        wcResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var wc = await wcResp.Content.ReadFromJsonAsync<WorkCenterDto>(JsonOpts);
        wc!.MachineIds.Should().Contain(machine.Id);
    }
}
