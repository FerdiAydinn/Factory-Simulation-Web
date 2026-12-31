using DFS.Application.Common;
using DFS.Application.DTOs.Resources;
using DFS.Application.Interfaces;
using DFS.Domain.Common;
using DFS.Domain.Entities.Production;
using DFS.Domain.Entities.Resources;
using DFS.Domain.Enums;

namespace DFS.Application.Services;

public sealed class ShiftService : IShiftService
{
    private readonly IJsonDataStore _store;
    private readonly ITenantContext _tenantContext;

    public ShiftService(IJsonDataStore store, ITenantContext tenantContext)
    {
        _store = store;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<ShiftDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Viewer);
        Guid orgId = _tenantContext.RequireOrganizationId();

        var shifts = await _store.ReadCollectionAsync<Shift>(CollectionPaths.Shifts(orgId), ct);
        return shifts
            .Where(s => s.OrganizationId == orgId && (!factoryId.HasValue || s.FactoryId == factoryId || s.FactoryId == null))
            .OrderBy(s => s.StartTime)
            .ThenBy(s => s.Code)
            .Select(MapDto)
            .ToList();
    }

    public async Task<ShiftDto> CreateAsync(SaveShiftRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        string code = request.Code.Trim().ToUpperInvariant();

        var created = await _store.UpdateCollectionAsync<Shift, Shift>(
            CollectionPaths.Shifts(orgId),
            list =>
            {
                if (list.Any(s => s.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("SHIFT_CODE_EXISTS", $"'{code}' vardiya kodu zaten kayıtlı.", 409);

                var entity = new Shift { OrganizationId = orgId, CreatedBy = actor };
                ApplyFields(entity, request, code);
                list.Add(entity);
                return (list, entity);
            },
            ct);

        return MapDto(created);
    }

    public async Task<ShiftDto> UpdateAsync(Guid id, SaveShiftRequest request, CancellationToken ct = default)
    {
        _tenantContext.RequireRole(UserRole.Engineer);
        Guid orgId = _tenantContext.RequireOrganizationId();
        string actor = _tenantContext.Email ?? "system";

        ValidateRequest(request);
        string code = request.Code.Trim().ToUpperInvariant();

        var updated = await _store.UpdateCollectionAsync<Shift, Shift>(
            CollectionPaths.Shifts(orgId),
            list =>
            {
                var target = list.FirstOrDefault(s => s.Id == id && s.OrganizationId == orgId)
                    ?? throw new DomainException("SHIFT_NOT_FOUND", "Vardiya bulunamadı.", 404);

                if (list.Any(s => s.Id != id && s.Code.Equals(code, StringComparison.OrdinalIgnoreCase)))
                    throw new DomainException("SHIFT_CODE_EXISTS", $"'{code}' vardiya kodu başka bir vardiyada kullanılıyor.", 409);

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

        var employees = await _store.ReadCollectionAsync<Employee>(CollectionPaths.Employees(orgId), ct);
        if (employees.Any(e => e.ShiftIds.Contains(id)))
            throw new DomainException("SHIFT_IN_USE", "Bu vardiya çalışanlara atanmış olduğu için silinemez.", 409);

        var wcs = await _store.ReadCollectionAsync<WorkCenter>(CollectionPaths.WorkCenters(orgId), ct);
        if (wcs.Any(wc => wc.ShiftIds.Contains(id)))
            throw new DomainException("SHIFT_IN_USE", "Bu vardiya iş merkezlerine atanmış olduğu için silinemez.", 409);

        await _store.UpdateCollectionAsync<Shift, bool>(
            CollectionPaths.Shifts(orgId),
            list =>
            {
                var target = list.FirstOrDefault(s => s.Id == id && s.OrganizationId == orgId)
                    ?? throw new DomainException("SHIFT_NOT_FOUND", "Vardiya bulunamadı.", 404);
                list.Remove(target);
                return (list, true);
            },
            ct);
    }

    private static void ValidateRequest(SaveShiftRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
            throw new DomainException("SHIFT_FIELDS_INVALID", "Vardiya kodu ve adı zorunludur.");
        if (!TimeOnly.TryParse(req.StartTime, out _) || !TimeOnly.TryParse(req.EndTime, out _))
            throw new DomainException("SHIFT_TIME_INVALID", "Başlangıç ve bitiş saatleri SS:DD formatında olmalıdır.");
        if (req.OvertimeMultiplier < 1.0)
            throw new DomainException("OVERTIME_MULTIPLIER_INVALID", "Fazla mesai katsayısı en az 1.0 olmalıdır.");
        if (req.HandoverMinutes < 0 || req.MaxOvertimeMinutesPerDay < 0)
            throw new DomainException("SHIFT_MINUTES_INVALID", "Süre değerleri negatif olamaz.");
    }

    private static void ApplyFields(Shift target, SaveShiftRequest req, string normalizedCode)
    {
        target.FactoryId = req.FactoryId;
        target.Code = normalizedCode;
        target.Name = req.Name.Trim();
        target.StartTime = req.StartTime.Trim();
        target.EndTime = req.EndTime.Trim();
        target.WorkingDays = req.WorkingDays.Distinct().ToList();
        target.Breaks = (req.Breaks ?? Array.Empty<ShiftBreakDto>())
            .Where(b => b.DurationMinutes > 0)
            .Select(b => new ShiftBreak
            {
                Name = string.IsNullOrWhiteSpace(b.Name) ? "Mola" : b.Name.Trim(),
                StartTime = b.StartTime,
                DurationMinutes = b.DurationMinutes,
                IsMealBreak = b.IsMealBreak
            })
            .ToList();
        target.AllowOvertime = req.AllowOvertime;
        target.MaxOvertimeMinutesPerDay = req.MaxOvertimeMinutesPerDay;
        target.OvertimeMultiplier = req.OvertimeMultiplier;
        target.AllowWeekendWork = req.AllowWeekendWork;
        target.HandoverMinutes = req.HandoverMinutes;
        target.Holidays = (req.Holidays ?? Array.Empty<HolidayEntryDto>())
            .Select(h => new HolidayEntry
            {
                Date = h.Date,
                Name = h.Name.Trim(),
                IsWorkingHoliday = h.IsWorkingHoliday
            })
            .ToList();
        target.IsActive = req.IsActive;
    }

    private static ShiftDto MapDto(Shift s) =>
        new(
            s.Id,
            s.OrganizationId,
            s.FactoryId,
            s.Code,
            s.Name,
            s.StartTime,
            s.EndTime,
            s.WorkingDays,
            s.Breaks.Select(b => new ShiftBreakDto(b.Name, b.StartTime, b.DurationMinutes, b.IsMealBreak)).ToList(),
            s.AllowOvertime,
            s.MaxOvertimeMinutesPerDay,
            s.OvertimeMultiplier,
            s.AllowWeekendWork,
            s.HandoverMinutes,
            s.Holidays.Select(h => new HolidayEntryDto(h.Date, h.Name, h.IsWorkingHoliday)).ToList(),
            s.IsActive,
            s.CreatedAtUtc);
}
