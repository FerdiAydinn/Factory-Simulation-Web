using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Resources;
using DFS.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class InventoryIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public InventoryIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_inv_int_{Guid.NewGuid():N}");
        _client = factory.WithWebHostBuilder(b => b.UseSetting("Storage:RootPath", _tempDbPath)).CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task Inventory_Seeded_Stocks_And_Movement_Recording_Work_EndToEnd()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("operator@dfs.local", "Demo123!"));
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var stocks = await _client.GetFromJsonAsync<List<StockItemDto>>("/api/inventory/stocks", JsonOpts);
        stocks.Should().HaveCount(6);

        var first = stocks!.First();
        var movResp = await _client.PostAsJsonAsync("/api/inventory/movements", new RecordStockMovementRequest(
            first.WarehouseId, first.MaterialId, StockMovementType.Inbound, 100, first.LotNumber, "IRS-TEST", "Test giriş"));
        movResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var updatedStocks = await _client.GetFromJsonAsync<List<StockItemDto>>("/api/inventory/stocks", JsonOpts);
        updatedStocks!.First(s => s.Id == first.Id).Quantity.Should().Be(first.Quantity + 100);
    }
}
