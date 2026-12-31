using DFS.Domain.Common;

namespace DFS.Domain.Entities.Resources;

public class ShiftBreak
{
    public string Name { get; set; } = "Mola";
    public string StartTime { get; set; } = "10:00";
    public int DurationMinutes { get; set; } = 15;
    public bool IsMealBreak { get; set; }
}

public class HolidayEntry
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsWorkingHoliday { get; set; }
}

/// <summary>
/// Vardiya, mola, yemek arası, fazla mesai, hafta sonu, resmî tatil ve devir-teslim tanımı.
/// </summary>
public class Shift : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string StartTime { get; set; } = "08:00";
    public string EndTime { get; set; } = "16:00";
    public List<DayOfWeek> WorkingDays { get; set; } = new()
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
    };
    public List<ShiftBreak> Breaks { get; set; } = new();
    public bool AllowOvertime { get; set; } = true;
    public int MaxOvertimeMinutesPerDay { get; set; } = 120;
    public double OvertimeMultiplier { get; set; } = 1.5;
    public bool AllowWeekendWork { get; set; }
    public int HandoverMinutes { get; set; } = 10;
    public List<HolidayEntry> Holidays { get; set; } = new();
    public bool IsActive { get; set; } = true;
}
