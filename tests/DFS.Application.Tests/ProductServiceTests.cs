using DFS.Application.DTOs.Production;
using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Domain.Common;
using DFS.Domain.Enums;
using DFS.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace DFS.Application.Tests;

public sealed class ProductServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonDataStore _store;

    public ProductServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dfs_prd_{Guid.NewGuid():N}");
        _store = new JsonDataStore(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task Product_Computes_Bom_Cost_And_Route_Totals_And_Blocks_Deleting_Used_Material()
    {
        var orgId = Guid.NewGuid();
        var tenant = new StubTenant(orgId, UserRole.Engineer);
        var invSvc = new InventoryService(_store, tenant);
        var wcSvc = new WorkCenterService(_store, tenant);
        var prdSvc = new ProductService(_store, tenant);

        var mat = await invSvc.CreateMaterialAsync(new SaveMaterialRequest("HM-10", "Sac", MaterialType.RawMaterial, "kg", 10, 5, 24, 50));
        var wc = await wcSvc.CreateAsync(new SaveWorkCenterRequest(null, "WC-10", "CNC Hattı", null, 1, 1, 10, 10, 1, null, null, null));

        var prd = await prdSvc.CreateAsync(new SaveProductRequest(
            null, "PRD-10", "Test Ürün", null, "Mamul", "Adet", 500, true,
            new[] { new SaveBomItemRequest(mat.Id, 2.0, 10.0) },
            new[] { new SaveRouteStepRequest(10, "İşleme", wc.Id, null, 120, 45, 1, 5) }));

        // 2.0 * (1 + 0.10) * 50 = 110
        prd.EstimatedMaterialCost.Should().Be(110);
        prd.TotalCycleTimeSec.Should().Be(45);
        prd.TotalSetupTimeSec.Should().Be(120);

        Func<Task> delMat = () => invSvc.DeleteMaterialAsync(mat.Id);
        await delMat.Should().ThrowAsync<DomainException>().Where(e => e.Code == "MATERIAL_IN_BOM" && e.StatusCode == 409);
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
