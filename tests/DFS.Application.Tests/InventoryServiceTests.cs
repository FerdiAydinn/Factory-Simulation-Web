using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace DFS.Application.Tests;

public sealed class InventoryServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;

    public InventoryServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_inv_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Inbound_And_Outbound_Updates_Stock_And_Blocks_Insufficient_Stock()
    {
        var orgId = Guid.NewGuid();
        var svc = new InventoryService(_store, new StubTenant(orgId, UserRole.Engineer));

        var wh = await svc.CreateWarehouseAsync(new SaveWarehouseRequest(null, "DEP-1", "Ana Depo", null, 1000));
        var mat = await svc.CreateMaterialAsync(new SaveMaterialRequest("HM-1", "Çelik", MaterialType.RawMaterial, "kg", 50, 20, 24, 30));

        await svc.RecordMovementAsync(new RecordStockMovementRequest(wh.Id, mat.Id, StockMovementType.Inbound, 100, "LOT-A"));
        await svc.RecordMovementAsync(new RecordStockMovementRequest(wh.Id, mat.Id, StockMovementType.Outbound, 70, "LOT-A"));

        var stocks = await svc.GetStocksAsync(wh.Id);
        stocks.Should().ContainSingle(s => s.Quantity == 30 && s.IsBelowMinimum && !s.IsBelowSafety);

        Func<Task> overdraw = () => svc.RecordMovementAsync(new RecordStockMovementRequest(
            wh.Id, mat.Id, StockMovementType.ProductionConsumption, 50, "LOT-A"));

        await overdraw.Should().ThrowAsync<DomainException>().Where(e => e.Code == "INSUFFICIENT_STOCK" && e.StatusCode == 409);
    }

    private sealed class StubTenant(Guid orgId, UserRole role) : ITenantContext
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? OrganizationId { get; } = orgId;
        public string? Email => "eng@dfs.local";
        public UserRole? Role { get; } = role;
        public bool IsAuthenticated => true;
        public Guid RequireOrganizationId() => orgId;
        public Guid RequireUserId() => UserId!.Value;
        public void RequireRole(UserRole minimumRole)
        {
            if (role < minimumRole) throw new DomainException("FORBIDDEN", "Yetkisiz", 403);
        }
    }
}
