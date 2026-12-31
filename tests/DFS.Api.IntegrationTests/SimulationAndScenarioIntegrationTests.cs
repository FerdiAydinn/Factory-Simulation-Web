using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Factories;
using DFS.Application.DTOs.Operations;
using DFS.Application.DTOs.Production;
using DFS.Application.DTOs.Simulation;
using DFS.Simulation.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class SimulationAndScenarioIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public SimulationAndScenarioIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_sim_int_{Guid.NewGuid():N}");
        _client = factory.WithWebHostBuilder(b => b.UseSetting("Storage:RootPath", _tempDbPath)).CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task EndToEnd_WorkOrders_Maintenance_Simulation_Kpis_And_ScenarioBatch_Work()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("muhendis@dfs.local", "Demo123!"));
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var factories = await _client.GetFromJsonAsync<List<FactoryDto>>("/api/factories", JsonOpts);
        var fab01 = factories!.First(f => f.Code == "FAB-01");

        var wos = await _client.GetFromJsonAsync<List<WorkOrderDto>>($"/api/work-orders?factoryId={fab01.Id}", JsonOpts);
        wos.Should().HaveCount(3);

        var maint = await _client.GetFromJsonAsync<List<MaintenanceRecordDto>>("/api/maintenance", JsonOpts);
        maint.Should().HaveCount(2);

        // Run simulation to completion
        var simResp = await _client.PostAsJsonAsync("/api/simulations", new CreateSimulationRequest(
            fab01.Id, "Entegrasyon Testi", 42, 4.0, 50.0, FailureModelType.Weibull, null, RunImmediatelyToEnd: true));
        simResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var run = await simResp.Content.ReadFromJsonAsync<SimulationRunEntity>(JsonOpts);
        run!.FinalKpis.Should().NotBeNull();
        run.FinalKpis!.TotalGoodParts.Should().BeGreaterThan(0);

        // Reports endpoint
        var kpiResp = await _client.GetFromJsonAsync<KpiReport>($"/api/reports/{run.Id}/kpis", JsonOpts);
        kpiResp!.MachineBreakdown.Should().NotBeEmpty();

        // Scenario Lab batch run
        var scenResp = await _client.PostAsJsonAsync("/api/scenarios", new SaveScenarioRequest(
            fab01.Id, "Hızlandırma Senaryosu", "Çevrim %20 düşürüldü",
            new ScenarioOverrides(CycleTimeMultiplier: 0.8, ExtraOperators: 1)));
        scenResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var scen = await scenResp.Content.ReadFromJsonAsync<ScenarioEntity>(JsonOpts);

        var batchResp = await _client.PostAsJsonAsync($"/api/scenarios/{scen!.Id}/run-batch",
            new RunScenarioBatchRequest(new[] { 10, 20 }, 4.0));
        batchResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var batchResult = await batchResp.Content.ReadFromJsonAsync<ScenarioEntity>(JsonOpts);
        batchResult!.LastBatchResult.Should().NotBeNull();
        batchResult.LastBatchResult!.SeedResults.Should().HaveCount(2);
    }
}
