using DFS.Domain.Common;
using DFS.Domain.Enums;

namespace DFS.Domain.Entities.Resources;

public class AbsenceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public AbsenceType Type { get; set; } = AbsenceType.UnplannedAbsence;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
}

/// <summary>
/// Fabrika çalışanı, yetkinlik seviyesi (1-5), maliyeti ve devamsızlık kayıtları.
/// </summary>
public class Employee : BaseEntity, ITenantEntity
{
    public Guid OrganizationId { get; set; }
    public Guid? FactoryId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = "Üretim";
    public string RoleTitle { get; set; } = "Operatör";
    public int SkillLevel { get; set; } = 3;
    public List<string> Skills { get; set; } = new();
    public double HourlyCost { get; set; } = 220.0;
    public double OvertimeHourlyCost { get; set; } = 330.0;
    public List<Guid> ShiftIds { get; set; } = new();
    public List<AbsenceRecord> Absences { get; set; } = new();
    public bool IsActive { get; set; } = true;
}
