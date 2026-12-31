using DFS.Application.Common;
using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class EmployeeService : IEmployeeService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public EmployeeService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var list = await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct);
        return list
            .Where(e => e.OrganizationId == orgId && (!factoryId.HasValue || e.FactoryId == factoryId || e.FactoryId == null))
            .OrderBy(e => e.EmployeeCode)
            .Select(MapDto)
            .ToList();
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetQualifiedForMachineAsync(Guid machineId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var machines = await _store.ReadCollectionAsync<Machine>(CollectionPaths.Machines(orgId), ct);
        var machine = machines.FirstOrDefault(m => m.Id == machineId && m.OrganizationId == orgId)
            ?? throw new DomainException("MACHINE_NOT_FOUND", "Makine bulunamadı.", 404);

        var employees = await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct);
        return employees
            .Where(e => e.OrganizationId == orgId && e.IsActive && e.SkillLevel >= machine.MinOperatorSkillLevel)
            .OrderByDescending(e => e.SkillLevel)
            .ThenBy(e => e.EmployeeCode)
            .Select(MapDto)
            .ToList();
    }

    public async Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        await ValidateShiftIdsAsync(orgId, request.ShiftIds, ct);

        string code = request.EmployeeCode.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<Employee, Employee>(
            CollectionPaths.Employees(orgId),
            list =>
            {
                if (list.Any(e => e.EmployeeCode.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("EMPLOYEE_CODE_EXISTS", $"'{code}' sicil kodu zaten kayıtlı.", 409);

                var entity = new Employee { OrganizationId = orgId, CreatedBy = actor };
                ApplyFields(entity, request, code);
                list.Add(entity);
                return (list, entity);
            },
            ct);

        return MapDto(created);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, SaveEmployeeRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        await ValidateShiftIdsAsync(orgId, request.ShiftIds, ct);

        string code = request.EmployeeCode.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<Employee, Employee>(
            CollectionPaths.Employees(orgId),
            list =>
            {
                var target = list.FirstOrDefault(e => e.Id == id && e.OrganizationId == orgId)
                    ?? throw new DomainException("EMPLOYEE_NOT_FOUND", "Çalışan bulunamadı.", 404);

                if (list.Any(e => e.Id != id && e.EmployeeCode.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("EMPLOYEE_CODE_EXISTS", $"'{code}' sicil kodu başka bir çalışanda kullanılıyor.", 409);

                ApplyFields(target, request, code);
                target.UpdatedAtUtc = DateTime.UtcNow;
                target.UpdatedBy = actor;
                return (list, target);
            },
            ct);

        return MapDto(updated);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        await _store.UpdateCollectionAsync<Employee, bool>(
            CollectionPaths.Employees(orgId),
            list =>
            {
                var target = list.FirstOrDefault(e => e.Id == id && e.OrganizationId == orgId)
                    ?? throw new DomainException("EMPLOYEE_NOT_FOUND", "Çalışan bulunamadı.", 404);

                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    public async Task<EmployeeDto> AddAbsenceAsync(Guid employeeId, AddAbsenceRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();

        if (request.EndDate < request.StartDate)
            throw new DomainException("ABSENCE_DATES_INVALID", "Bitiş tarihi başlangıç tarihinden önce olamaz.");

        var updated = await _store.UpdateCollectionAsync<Employee, Employee>(
            CollectionPaths.Employees(orgId),
            list =>
            {
                var target = list.FirstOrDefault(e => e.Id == employeeId && e.OrganizationId == orgId)
                    ?? throw new DomainException("EMPLOYEE_NOT_FOUND", "Çalışan bulunamadı.", 404);

                target.Absences.Add(new AbsenceRecord
                {
                    Type = request.Type,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    Reason = request.Reason?.Trim()
                });
                target.UpdatedAtUtc = DateTime.UtcNow;
                return (list, target);
            },
            ct);

        return MapDto(updated);
    }

    public async Task<EmployeeDto> RemoveAbsenceAsync(Guid employeeId, Guid absenceId, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Operator);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var updated = await _store.UpdateCollectionAsync<Employee, Employee>(
            CollectionPaths.Employees(orgId),
            list =>
            {
                var target = list.FirstOrDefault(e => e.Id == employeeId && e.OrganizationId == orgId)
                    ?? throw new DomainException("EMPLOYEE_NOT_FOUND", "Çalışan bulunamadı.", 404);

                target.Absences.RemoveAll(a => a.Id == absenceId);
                target.UpdatedAtUtc = DateTime.UtcNow;
                return (list, target);
            },
            ct);

        return MapDto(updated);
    }

    private async Task ValidateShiftIdsAsync(Guid orgId, IReadOnlyList<Guid>? shiftIds, CancellationToken ct)
    {
        if (shiftIds is null || shiftIds.Count == 0) return;
        var shifts = await _store.ReadCollectionAsync<Shift>(CollectionPaths.Shifts(orgId), ct);
        foreach (var sid in shiftIds)
        {
            if (!shifts.Any(s => s.Id == sid && s.OrganizationId == orgId))
                throw new DomainException("SHIFT_NOT_FOUND", "Atanan vardiya bulunamadı.", 404);
        }
    }

    private static void ValidateRequest(SaveEmployeeRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.EmployeeCode) || string.IsNullOrWhiteSpace(req.FullName))
            throw new DomainException("EMPLOYEE_FIELDS_INVALID", "Sicil kodu ve ad soyad zorunludur.");
        if (req.SkillLevel is < 1 or > 5)
            throw new DomainException("SKILL_LEVEL_INVALID", "Yetkinlik seviyesi 1 ile 5 arasında olmalıdır.");
        if (req.HourlyCost < 0 || req.OvertimeHourlyCost < 0)
            throw new DomainException("EMPLOYEE_COST_INVALID", "Saatlik maliyet negatif olamaz.");
    }

    private static void ApplyFields(Employee target, SaveEmployeeRequest req, string normalizedCode)
    {
        target.FactoryId = req.FactoryId;
        target.EmployeeCode = normalizedCode;
        target.FullName = req.FullName.Trim();
        target.Department = string.IsNullOrWhiteSpace(req.Department) ? "Üretim" : req.Department.Trim();
        target.RoleTitle = string.IsNullOrWhiteSpace(req.RoleTitle) ? "Operatör" : req.RoleTitle.Trim();
        target.SkillLevel = req.SkillLevel;
        target.Skills = (req.Skills ?? Array.Empty<string>())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        target.HourlyCost = req.HourlyCost;
        target.OvertimeHourlyCost = req.OvertimeHourlyCost;
        target.ShiftIds = req.ShiftIds?.Distinct().ToList() ?? new List<Guid>();
        target.IsActive = req.IsActive;
    }

    private static EmployeeDto MapDto(Employee e) =>
        new(
            e.Id,
            e.OrganizationId,
            e.FactoryId,
            e.EmployeeCode,
            e.FullName,
            e.Department,
            e.RoleTitle,
            e.SkillLevel,
            e.Skills,
            e.HourlyCost,
            e.OvertimeHourlyCost,
            e.ShiftIds,
            e.Absences.Select(a => new AbsenceRecordDto(a.Id, a.Type, a.StartDate, a.EndDate, a.Reason)).ToList(),
            e.IsActive,
            e.CreatedAtUtc);
}
