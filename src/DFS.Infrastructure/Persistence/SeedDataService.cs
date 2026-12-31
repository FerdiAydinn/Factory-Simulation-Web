using DFS.Application.Common;
using DFS.Application.Interfaces;
using DFS.Domain.Entities.Factory;
using DFS.Domain.Entities.Identity;
using DFS.Domain.Entities.Operations;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace DFS.Infrastructure.Persistence;

/// <summary>
/// Boş kurulumda örnek organizasyon ve rol kullanıcılarını idempotent olarak oluşturur.
/// </summary>
public sealed class SeedDataService
{
    private readonly IJsonDataStore _store;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<SeedDataService> _logger;

    public SeedDataService(
        IJsonDataStore store,
        IPasswordHasher passwordHasher,
        ILogger<SeedDataService> logger)
    {
        _store = store;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var orgs = await _store.ReadCollectionAsync<Organization>(CollectionPaths.Organizations, ct);
        if (orgs.Count > 0)
        {
            return;
        }

        var demoOrg = new Organization
        {
            Name = "DFS Demo Üretim A.Ş.",
            Code = "DFS-DEMO",
            Industry = "Otomotiv & Makine İmalatı",
            DefaultLanguage = "tr",
            IsActive = true,
            CreatedBy = "seed"
        };

        await _store.WriteCollectionAsync(CollectionPaths.Organizations, new List<Organization> { demoOrg }, ct);

        string defaultHash = _passwordHasher.Hash("Demo123!");
        var demoUsers = new List<User>
        {
            new()
            {
                OrganizationId = demoOrg.Id,
                Email = "admin@dfs.local",
                FullName = "Ahmet Yılmaz (Yönetici)",
                PasswordHash = defaultHash,
                Role = UserRole.Admin,
                PreferredLanguage = "tr",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                OrganizationId = demoOrg.Id,
                Email = "muhendis@dfs.local",
                FullName = "Elif Kaya (Üretim Mühendisi)",
                PasswordHash = defaultHash,
                Role = UserRole.Engineer,
                PreferredLanguage = "tr",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                OrganizationId = demoOrg.Id,
                Email = "operator@dfs.local",
                FullName = "Mehmet Demir (Hat Operatörü)",
                PasswordHash = defaultHash,
                Role = UserRole.Operator,
                PreferredLanguage = "tr",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                OrganizationId = demoOrg.Id,
                Email = "izleyici@dfs.local",
                FullName = "Zeynep Aksoy (Görüntüleyici)",
                PasswordHash = defaultHash,
                Role = UserRole.Viewer,
                PreferredLanguage = "tr",
                IsActive = true,
                CreatedBy = "seed"
            }
        };

        await _store.WriteCollectionAsync(CollectionPaths.Users, demoUsers, ct);
        await SeedDemoFactoriesAsync(demoOrg.Id, ct);
        _logger.LogInformation("Demo organizasyon ve 4 rol kullanıcısı (DFS-DEMO) oluşturuldu.");
    }

    private async Task SeedDemoFactoriesAsync(Guid orgId, CancellationToken ct)
    {
        var existing = await _store.ReadCollectionAsync<Factory>(CollectionPaths.Factories(orgId), ct);
        if (existing.Count > 0) return;

        var f1 = new Factory
        {
            OrganizationId = orgId,
            Code = "FAB-01",
            Name = "Ana Montaj Fabrikası",
            Description = "Otomotiv alt montaj ve son kontrol tesisleri",
            Location = "Bursa OSB",
            Industry = "Otomotiv",
            WidthMeters = 140,
            LengthMeters = 90,
            CreatedBy = "seed"
        };
        var f1v1 = new FactoryVersion
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            VersionNumber = 1,
            VersionTag = "v1.0",
            Notes = "Temel yerleşim (Yayında)",
            IsLocked = true,
            LockedAtUtc = DateTime.UtcNow,
            LockedBy = "seed",
            CreatedBy = "seed"
        };
        var f1v2 = new FactoryVersion
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            VersionNumber = 2,
            VersionTag = "v1.1",
            Notes = "Yeni robotik kaynak hücresi taslağı",
            IsLocked = false,
            CreatedBy = "seed"
        };
        f1.ActiveVersionId = f1v2.Id;

        var f2 = new Factory
        {
            OrganizationId = orgId,
            Code = "FAB-02",
            Name = "Talaşlı İmalat Tesisi",
            Description = "CNC işleme merkezleri ve kalite laboratuvarı",
            Location = "Kocaeli TOSB",
            Industry = "Makine İmalatı",
            WidthMeters = 100,
            LengthMeters = 70,
            CreatedBy = "seed"
        };
        var f2v1 = new FactoryVersion
        {
            OrganizationId = orgId,
            FactoryId = f2.Id,
            VersionNumber = 1,
            VersionTag = "v1.0",
            Notes = "Başlangıç konfigürasyonu",
            IsLocked = false,
            CreatedBy = "seed"
        };
        f2.ActiveVersionId = f2v1.Id;

        await _store.WriteCollectionAsync(CollectionPaths.Factories(orgId), new List<Factory> { f1, f2 }, ct);
        await _store.WriteCollectionAsync(CollectionPaths.FactoryVersions(orgId), new List<FactoryVersion> { f1v1, f1v2, f2v1 }, ct);

        // Starter 2D layout for FAB-01 active draft (v1.1)
        var nWh = new LayoutNode { Type = LayoutObjectType.Warehouse, Code = "DEP-01", Name = "Hammadde Deposu", X = 60, Y = 160, Width = 110, Height = 90 };
        var nBuf = new LayoutNode { Type = LayoutObjectType.BufferZone, Code = "TMP-01", Name = "Giriş Tamponu", X = 230, Y = 175, Width = 80, Height = 60 };
        var nM1 = new LayoutNode { Type = LayoutObjectType.Machine, Code = "CNC-01", Name = "CNC İşleme Merkezi", X = 370, Y = 165, Width = 100, Height = 80 };
        var nRob = new LayoutNode { Type = LayoutObjectType.Robot, Code = "RBT-01", Name = "Kaynak Robotu", X = 540, Y = 165, Width = 90, Height = 80 };
        var nQc = new LayoutNode { Type = LayoutObjectType.QualityControl, Code = "KK-01", Name = "Kalite Kontrol", X = 700, Y = 165, Width = 95, Height = 80 };
        var nShip = new LayoutNode { Type = LayoutObjectType.ShippingArea, Code = "SVK-01", Name = "Sevkiyat Alanı", X = 860, Y = 160, Width = 110, Height = 90 };

        var starterLayout = new FactoryLayout
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            FactoryVersionId = f1v2.Id,
            GridSizeMeters = 1.0,
            CreatedBy = "seed",
            Nodes = new List<LayoutNode> { nWh, nBuf, nM1, nRob, nQc, nShip },
            Connections = new List<LayoutConnection>
            {
                new() { SourceNodeId = nWh.Id, TargetNodeId = nBuf.Id, TransportTimeSec = 12, Capacity = 20, Direction = ConnectionDirection.Forward, Label = "Forklift" },
                new() { SourceNodeId = nBuf.Id, TargetNodeId = nM1.Id, TransportTimeSec = 4, Capacity = 10, Direction = ConnectionDirection.Forward },
                new() { SourceNodeId = nM1.Id, TargetNodeId = nRob.Id, TransportTimeSec = 6, Capacity = 5, Direction = ConnectionDirection.Forward, Label = "Konveyör" },
                new() { SourceNodeId = nRob.Id, TargetNodeId = nQc.Id, TransportTimeSec = 5, Capacity = 5, Direction = ConnectionDirection.Forward },
                new() { SourceNodeId = nQc.Id, TargetNodeId = nShip.Id, TransportTimeSec = 10, Capacity = 15, Direction = ConnectionDirection.Forward }
            }
        };
        await _store.WriteCollectionAsync(CollectionPaths.Layouts(orgId), new List<FactoryLayout> { starterLayout }, ct);

        // Seed starter machines and work centers
        var mCnc = new Machine
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "CNC-01",
            Name = "5-Eksen CNC İşleme Merkezi",
            Type = MachineType.CNC,
            DefaultCycleTimeSec = 45,
            SetupTimeSec = 600,
            Capacity = 1,
            RequiredOperators = 1,
            MinOperatorSkillLevel = 3,
            EnergyConsumptionKw = 24.5,
            HourlyCost = 680,
            MtbfHours = 180,
            MttrMinutes = 45,
            ScrapRatePercent = 1.2,
            MaintenancePeriodHours = 250,
            CreatedBy = "seed"
        };
        var mRobot = new Machine
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "RBT-01",
            Name = "6-Eksen Kaynak Robotu",
            Type = MachineType.WeldingRobot,
            DefaultCycleTimeSec = 22,
            SetupTimeSec = 300,
            Capacity = 1,
            RequiredOperators = 0,
            MinOperatorSkillLevel = 1,
            EnergyConsumptionKw = 14.0,
            HourlyCost = 490,
            MtbfHours = 220,
            MttrMinutes = 35,
            ScrapRatePercent = 0.8,
            MaintenancePeriodHours = 300,
            CreatedBy = "seed"
        };
        var mQc = new Machine
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "KK-01",
            Name = "CMM Optik Kalite Test İstasyonu",
            Type = MachineType.QualityTester,
            DefaultCycleTimeSec = 25,
            SetupTimeSec = 120,
            Capacity = 1,
            RequiredOperators = 1,
            MinOperatorSkillLevel = 4,
            EnergyConsumptionKw = 3.2,
            HourlyCost = 420,
            MtbfHours = 400,
            MttrMinutes = 30,
            ScrapRatePercent = 0.0,
            MaintenancePeriodHours = 500,
            CreatedBy = "seed"
        };
        await _store.WriteCollectionAsync(CollectionPaths.Machines(orgId), new List<Machine> { mCnc, mRobot, mQc }, ct);

        var wc1 = new WorkCenter
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "WC-ISLEME",
            Name = "CNC & Robot İşleme Hattı",
            Description = "Ana gövde işleme ve kaynak hücresi",
            Capacity = 2,
            RequiredOperators = 1,
            InputBufferCapacity = 20,
            OutputBufferCapacity = 15,
            Priority = 2,
            MachineIds = new List<Guid> { mCnc.Id, mRobot.Id },
            CreatedBy = "seed"
        };
        var wc2 = new WorkCenter
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "WC-KALITE",
            Name = "Son Kalite Kontrol Merkezi",
            Description = "CMM ölçüm ve final onay istasyonu",
            Capacity = 1,
            RequiredOperators = 1,
            InputBufferCapacity = 15,
            OutputBufferCapacity = 30,
            Priority = 1,
            MachineIds = new List<Guid> { mQc.Id },
            CreatedBy = "seed"
        };
        await _store.WriteCollectionAsync(CollectionPaths.WorkCenters(orgId), new List<WorkCenter> { wc1, wc2 }, ct);

        // Seed starter shifts & employees
        var s1 = new Shift
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "VRD-01",
            Name = "Gündüz Vardiyası",
            StartTime = "08:00",
            EndTime = "16:00",
            AllowOvertime = true,
            MaxOvertimeMinutesPerDay = 120,
            OvertimeMultiplier = 1.5,
            HandoverMinutes = 10,
            Breaks = new List<ShiftBreak>
            {
                new() { Name = "Çay Molası", StartTime = "10:00", DurationMinutes = 15, IsMealBreak = false },
                new() { Name = "Öğle Yemeği", StartTime = "12:30", DurationMinutes = 45, IsMealBreak = true }
            },
            Holidays = new List<HolidayEntry>
            {
                new() { Date = new DateOnly(2026, 10, 29), Name = "Cumhuriyet Bayramı", IsWorkingHoliday = false }
            },
            CreatedBy = "seed"
        };
        var s2 = new Shift
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "VRD-02",
            Name = "Akşam Vardiyası",
            StartTime = "16:00",
            EndTime = "00:00",
            AllowOvertime = true,
            MaxOvertimeMinutesPerDay = 90,
            OvertimeMultiplier = 1.75,
            HandoverMinutes = 10,
            Breaks = new List<ShiftBreak>
            {
                new() { Name = "Akşam Yemeği", StartTime = "20:00", DurationMinutes = 45, IsMealBreak = true }
            },
            CreatedBy = "seed"
        };
        await _store.WriteCollectionAsync(CollectionPaths.Shifts(orgId), new List<Shift> { s1, s2 }, ct);

        var e1 = new Employee
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            EmployeeCode = "PRS-001",
            FullName = "Murat Kaya",
            Department = "Talaşlı İmalat",
            RoleTitle = "Kıdemli CNC Operatörü",
            SkillLevel = 4,
            Skills = new List<string> { "CNC-5X", "CAM", "Teknik Resim" },
            HourlyCost = 260,
            OvertimeHourlyCost = 390,
            ShiftIds = new List<Guid> { s1.Id },
            CreatedBy = "seed"
        };
        var e2 = new Employee
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            EmployeeCode = "PRS-002",
            FullName = "Ayşe Demir",
            Department = "Montaj",
            RoleTitle = "Montaj Operatörü",
            SkillLevel = 2,
            Skills = new List<string> { "Montaj", "Kaynak Gözlem" },
            HourlyCost = 210,
            OvertimeHourlyCost = 315,
            ShiftIds = new List<Guid> { s1.Id, s2.Id },
            CreatedBy = "seed"
        };
        var e3 = new Employee
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            EmployeeCode = "PRS-003",
            FullName = "Caner Şahin",
            Department = "Kalite Güvence",
            RoleTitle = "CMM Kalite Teknisyeni",
            SkillLevel = 5,
            Skills = new List<string> { "CMM", "SPC", "ISO-9001" },
            HourlyCost = 290,
            OvertimeHourlyCost = 435,
            ShiftIds = new List<Guid> { s1.Id },
            CreatedBy = "seed"
        };
        await _store.WriteCollectionAsync(CollectionPaths.Employees(orgId), new List<Employee> { e1, e2, e3 }, ct);

        // Seed starter warehouses, materials, stocks & movements
        var whRaw = new Warehouse { OrganizationId = orgId, FactoryId = f1.Id, Code = "DEP-HAM", Name = "Hammadde & Yedek Parça Deposu", Location = "Hol A", Capacity = 20000, CreatedBy = "seed" };
        var whFin = new Warehouse { OrganizationId = orgId, FactoryId = f1.Id, Code = "DEP-MAM", Name = "Mamul Sevkiyat Deposu", Location = "Hol C", Capacity = 15000, CreatedBy = "seed" };
        await _store.WriteCollectionAsync(CollectionPaths.Warehouses(orgId), new List<Warehouse> { whRaw, whFin }, ct);

        var matSteel = new Material { OrganizationId = orgId, Code = "HM-SAC-01", Name = "DKP Sac Levha 2mm", Type = MaterialType.RawMaterial, Unit = "kg", MinimumStock = 500, SafetyStock = 300, LeadTimeHours = 48, UnitCost = 42.5, CreatedBy = "seed" };
        var matAlum = new Material { OrganizationId = orgId, Code = "HM-ALU-01", Name = "Alüminyum Kütük 6061", Type = MaterialType.RawMaterial, Unit = "kg", MinimumStock = 300, SafetyStock = 200, LeadTimeHours = 72, UnitCost = 115.0, CreatedBy = "seed" };
        var matSemi = new Material { OrganizationId = orgId, Code = "YM-GOV-01", Name = "İşlenmiş Şasi Gövdesi", Type = MaterialType.SemiFinished, Unit = "Adet", MinimumStock = 40, SafetyStock = 20, LeadTimeHours = 12, UnitCost = 480.0, CreatedBy = "seed" };
        var matProd = new Material { OrganizationId = orgId, Code = "MM-AKS-100", Name = "Otomotiv Aks Grubu A100", Type = MaterialType.FinishedGood, Unit = "Adet", MinimumStock = 25, SafetyStock = 10, LeadTimeHours = 8, UnitCost = 1450.0, CreatedBy = "seed" };
        var matAux = new Material { OrganizationId = orgId, Code = "YD-CVT-M8", Name = "M8 Çelik Cıvata Seti", Type = MaterialType.Auxiliary, Unit = "Adet", MinimumStock = 1000, SafetyStock = 500, LeadTimeHours = 24, UnitCost = 2.4, CreatedBy = "seed" };
        var matCool = new Material { OrganizationId = orgId, Code = "SRF-YAG-01", Name = "CNC Kesme Sıvısı", Type = MaterialType.Consumable, Unit = "Litre", MinimumStock = 100, SafetyStock = 50, LeadTimeHours = 24, UnitCost = 95.0, CreatedBy = "seed" };
        var matSpare = new Material { OrganizationId = orgId, Code = "YDK-RUL-6205", Name = "Spindle Rulman 6205-2RS", Type = MaterialType.SparePart, Unit = "Adet", MinimumStock = 6, SafetyStock = 4, LeadTimeHours = 48, UnitCost = 620.0, CreatedBy = "seed" };
        await _store.WriteCollectionAsync(CollectionPaths.Materials(orgId), new List<Material> { matSteel, matAlum, matSemi, matProd, matAux, matCool, matSpare }, ct);

        var stocks = new List<StockItem>
        {
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matSteel.Id, LotNumber = "LOT-2601", Quantity = 2400, CreatedBy = "seed" },
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matAlum.Id, LotNumber = "LOT-2602", Quantity = 850, CreatedBy = "seed" },
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matAux.Id, LotNumber = "LOT-2603", Quantity = 5000, CreatedBy = "seed" },
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matCool.Id, LotNumber = "LOT-2604", Quantity = 80, CreatedBy = "seed" },
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matSpare.Id, LotNumber = "LOT-2605", Quantity = 10, CreatedBy = "seed" },
            new() { OrganizationId = orgId, WarehouseId = whFin.Id, MaterialId = matProd.Id, LotNumber = "LOT-2606", Quantity = 35, CreatedBy = "seed" }
        };
        await _store.WriteCollectionAsync(CollectionPaths.Stocks(orgId), stocks, ct);

        var movements = new List<StockMovement>
        {
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matSteel.Id, Type = StockMovementType.Inbound, Quantity = 2400, LotNumber = "LOT-2601", ReferenceNo = "IRS-1001", Notes = "Açılış stoğu", CreatedBy = "seed" },
            new() { OrganizationId = orgId, WarehouseId = whRaw.Id, MaterialId = matAlum.Id, Type = StockMovementType.Inbound, Quantity = 850, LotNumber = "LOT-2602", ReferenceNo = "IRS-1002", Notes = "Açılış stoğu", CreatedBy = "seed" }
        };
        await _store.WriteCollectionAsync(CollectionPaths.StockMovements(orgId), movements, ct);

        // Seed starter products with BOM and Route steps
        var p1 = new Product
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "PRD-AKS-100",
            Name = "Otomotiv Aks Grubu A100",
            Description = "CNC işleme, robotik kaynak ve CMM kalite onaylı ön aks grubu",
            Category = "Otomotiv Alt Montaj",
            Unit = "Adet",
            SellingPrice = 2450,
            IsActive = true,
            CreatedBy = "seed",
            BomItems = new List<BomItem>
            {
                new() { MaterialId = matSteel.Id, QuantityPerUnit = 4.5, ScrapFactorPercent = 2.0, Notes = "Ana gövde sacı" },
                new() { MaterialId = matAlum.Id, QuantityPerUnit = 1.8, ScrapFactorPercent = 1.5, Notes = "Taşıyıcı flanş" },
                new() { MaterialId = matAux.Id, QuantityPerUnit = 8.0, ScrapFactorPercent = 0, Notes = "Bağlantı cıvataları" }
            },
            RouteSteps = new List<RouteStep>
            {
                new() { StepNumber = 10, OperationName = "CNC Gövde İşleme", WorkCenterId = wc1.Id, PreferredMachineId = mCnc.Id, SetupTimeSec = 300, CycleTimeSec = 45, RequiredOperators = 1, TransportTimeToNextSec = 6 },
                new() { StepNumber = 20, OperationName = "Robotik Kaynak", WorkCenterId = wc1.Id, PreferredMachineId = mRobot.Id, SetupTimeSec = 180, CycleTimeSec = 22, RequiredOperators = 0, TransportTimeToNextSec = 5 },
                new() { StepNumber = 30, OperationName = "CMM Kalite Kontrol", WorkCenterId = wc2.Id, PreferredMachineId = mQc.Id, SetupTimeSec = 60, CycleTimeSec = 25, RequiredOperators = 1, TransportTimeToNextSec = 10 }
            }
        };

        var p2 = new Product
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            Code = "PRD-SASI-200",
            Name = "Alüminyum Taşıyıcı Kiriş B200",
            Description = "Hafif alaşım CNC işlenmiş taşıyıcı kiriş",
            Category = "Yapısal Parça",
            Unit = "Adet",
            SellingPrice = 1650,
            IsActive = true,
            CreatedBy = "seed",
            BomItems = new List<BomItem>
            {
                new() { MaterialId = matAlum.Id, QuantityPerUnit = 3.2, ScrapFactorPercent = 3.0 },
                new() { MaterialId = matAux.Id, QuantityPerUnit = 4.0, ScrapFactorPercent = 0 }
            },
            RouteSteps = new List<RouteStep>
            {
                new() { StepNumber = 10, OperationName = "CNC Kaba & İnce İşleme", WorkCenterId = wc1.Id, PreferredMachineId = mCnc.Id, SetupTimeSec = 420, CycleTimeSec = 55, RequiredOperators = 1, TransportTimeToNextSec = 5 },
                new() { StepNumber = 20, OperationName = "Final Ölçüm", WorkCenterId = wc2.Id, PreferredMachineId = mQc.Id, SetupTimeSec = 60, CycleTimeSec = 20, RequiredOperators = 1, TransportTimeToNextSec = 8 }
            }
        };

        await _store.WriteCollectionAsync(CollectionPaths.Products(orgId), new List<Product> { p1, p2 }, ct);

        // Seed starter work orders
        var wo1 = new WorkOrder
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            OrderNumber = "IE-2026-001",
            ProductId = p1.Id,
            Quantity = 80,
            PriorityRule = PriorityRule.EDD,
            ManualPriority = 2,
            DueDateUtc = DateTime.UtcNow.AddDays(2),
            AssignedWorkCenterId = wc1.Id,
            TargetDurationMinutes = Math.Round((540 + 92 * 80) / 60.0, 1),
            Status = WorkOrderStatus.Released,
            CreatedBy = "seed",
            OperationLogs = p1.RouteSteps.Select(r => new WorkOrderOperationLog { StepNumber = r.StepNumber, OperationName = r.OperationName, WorkCenterId = r.WorkCenterId }).ToList()
        };
        var wo2 = new WorkOrder
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            OrderNumber = "IE-2026-002",
            ProductId = p2.Id,
            Quantity = 50,
            PriorityRule = PriorityRule.SPT,
            ManualPriority = 5,
            DueDateUtc = DateTime.UtcNow.AddDays(4),
            AssignedWorkCenterId = wc1.Id,
            TargetDurationMinutes = Math.Round((480 + 75 * 50) / 60.0, 1),
            Status = WorkOrderStatus.Planned,
            CreatedBy = "seed",
            OperationLogs = p2.RouteSteps.Select(r => new WorkOrderOperationLog { StepNumber = r.StepNumber, OperationName = r.OperationName, WorkCenterId = r.WorkCenterId }).ToList()
        };
        var wo3 = new WorkOrder
        {
            OrganizationId = orgId,
            FactoryId = f1.Id,
            OrderNumber = "IE-2026-003",
            ProductId = p1.Id,
            Quantity = 30,
            PriorityRule = PriorityRule.Manual,
            ManualPriority = 1,
            DueDateUtc = DateTime.UtcNow.AddDays(1),
            AssignedWorkCenterId = wc1.Id,
            TargetDurationMinutes = Math.Round((540 + 92 * 30) / 60.0, 1),
            Status = WorkOrderStatus.InProgress,
            CreatedBy = "seed",
            OperationLogs = p1.RouteSteps.Select(r => new WorkOrderOperationLog { StepNumber = r.StepNumber, OperationName = r.OperationName, WorkCenterId = r.WorkCenterId, StartedAtUtc = DateTime.UtcNow.AddHours(-2) }).ToList()
        };
        await _store.WriteCollectionAsync(CollectionPaths.WorkOrders(orgId), new List<WorkOrder> { wo1, wo2, wo3 }, ct);

        // Seed starter maintenance records
        var maint1 = new MaintenanceRecord
        {
            OrganizationId = orgId,
            MachineId = mCnc.Id,
            Type = MaintenanceType.Planned,
            Status = MaintenanceStatus.Scheduled,
            Title = "Spindle Rulman Periyodik Bakımı",
            Description = "250 saatlik planlı yağlama ve rulman kontrolü",
            ScheduledAtUtc = DateTime.UtcNow.AddDays(3),
            EstimatedDurationMinutes = 45,
            SparePartMaterialId = matSpare.Id,
            SparePartQuantity = 1,
            AssignedEmployeeId = e1.Id,
            Cost = 1250,
            CreatedBy = "seed"
        };
        var maint2 = new MaintenanceRecord
        {
            OrganizationId = orgId,
            MachineId = mRobot.Id,
            Type = MaintenanceType.Unplanned,
            Status = MaintenanceStatus.Completed,
            Title = "Kaynak Torcu Sensör Kalibrasyonu",
            Description = "Ark algılama gecikmesi giderildi",
            ScheduledAtUtc = DateTime.UtcNow.AddDays(-2),
            CompletedAtUtc = DateTime.UtcNow.AddDays(-2).AddMinutes(35),
            EstimatedDurationMinutes = 35,
            AssignedEmployeeId = e3.Id,
            Cost = 650,
            CreatedBy = "seed"
        };
        await _store.WriteCollectionAsync(CollectionPaths.MaintenanceRecords(orgId), new List<MaintenanceRecord> { maint1, maint2 }, ct);
    }
}
