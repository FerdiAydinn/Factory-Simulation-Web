namespace DFS.Application.Common;

/// <summary>
/// JSON veritabanındaki koleksiyon dosya yollarını merkezi olarak tanımlar.
/// </summary>
public static class CollectionPaths
{
    public const string Organizations = "system/organizations.json";
    public const string Users = "system/users.json";
    public const string Migrations = "system/migrations.json";

    public static string TenantCollection(Guid organizationId, string name) =>
        $"tenants/{organizationId:D}/{name}.json";

    public static string Factories(Guid organizationId) => TenantCollection(organizationId, "factories");
    public static string FactoryVersions(Guid organizationId) => TenantCollection(organizationId, "factory_versions");
    public static string Layouts(Guid organizationId) => TenantCollection(organizationId, "layouts");
    public static string Machines(Guid organizationId) => TenantCollection(organizationId, "machines");
    public static string WorkCenters(Guid organizationId) => TenantCollection(organizationId, "work_centers");
    public static string Employees(Guid organizationId) => TenantCollection(organizationId, "employees");
    public static string Shifts(Guid organizationId) => TenantCollection(organizationId, "shifts");
    public static string Materials(Guid organizationId) => TenantCollection(organizationId, "materials");
    public static string Warehouses(Guid organizationId) => TenantCollection(organizationId, "warehouses");
    public static string Stocks(Guid organizationId) => TenantCollection(organizationId, "stocks");
    public static string StockMovements(Guid organizationId) => TenantCollection(organizationId, "stock_movements");
    public static string Products(Guid organizationId) => TenantCollection(organizationId, "products");
    public static string WorkOrders(Guid organizationId) => TenantCollection(organizationId, "work_orders");
    public static string MaintenanceRecords(Guid organizationId) => TenantCollection(organizationId, "maintenances");
    public static string SimulationRuns(Guid organizationId) => $"simulations/{organizationId:D}/runs.json";
    public static string SimulationRunDetail(Guid organizationId, Guid runId) => $"simulations/{organizationId:D}/{runId:D}_detail.json";
    public static string Scenarios(Guid organizationId) => TenantCollection(organizationId, "scenarios");
}
