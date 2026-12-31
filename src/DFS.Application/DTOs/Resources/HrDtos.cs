using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Resources;

public sealed record AbsenceRecordDto(
    Guid Id,
    AbsenceType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Reason);

public sealed record AddAbsenceRequest(
    AbsenceType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    string? Reason);

public sealed record EmployeeDto(
    Guid Id,
    Guid OrganizationId,
    Guid? FactoryId,
    string EmployeeCode,
    string FullName,
    string Department,
    string RoleTitle,
    int SkillLevel,
    IReadOnlyList<string> Skills,
    double HourlyCost,
    double OvertimeHourlyCost,
    IReadOnlyList<Guid> ShiftIds,
    IReadOnlyList<AbsenceRecordDto> Absences,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record SaveEmployeeRequest(
    Guid? FactoryId,
    string EmployeeCode,
    string FullName,
    string Department,
    string RoleTitle,
    int SkillLevel,
    IReadOnlyList<string>? Skills,
    double HourlyCost,
    double OvertimeHourlyCost,
    IReadOnlyList<Guid>? ShiftIds,
    bool IsActive = true);

public sealed record ShiftBreakDto(
    string Name,
    string StartTime,
    int DurationMinutes,
    bool IsMealBreak);

public sealed record HolidayEntryDto(
    DateOnly Date,
    string Name,
    bool IsWorkingHoliday);

public sealed record ShiftDto(
    Guid Id,
    Guid OrganizationId,
    Guid? FactoryId,
    string Code,
    string Name,
    string StartTime,
    string EndTime,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<ShiftBreakDto> Breaks,
    bool AllowOvertime,
    int MaxOvertimeMinutesPerDay,
    double OvertimeMultiplier,
    bool AllowWeekendWork,
    int HandoverMinutes,
    IReadOnlyList<HolidayEntryDto> Holidays,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record SaveShiftRequest(
    Guid? FactoryId,
    string Code,
    string Name,
    string StartTime,
    string EndTime,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<ShiftBreakDto>? Breaks,
    bool AllowOvertime,
    int MaxOvertimeMinutesPerDay,
    double OvertimeMultiplier,
    bool AllowWeekendWork,
    int HandoverMinutes,
    IReadOnlyList<HolidayEntryDto>? Holidays,
    bool IsActive = true);
