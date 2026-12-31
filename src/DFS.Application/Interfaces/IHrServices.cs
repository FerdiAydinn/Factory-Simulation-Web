using DFS.Application.DTOs.Resources;

namespace DFS.Application.Interfaces;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default);
    Task<IReadOnlyList<EmployeeDto>> GetQualifiedForMachineAsync(Guid machineId, CancellationToken ct = default);
    Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct = default);
    Task<EmployeeDto> UpdateAsync(Guid id, SaveEmployeeRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<EmployeeDto> AddAbsenceAsync(Guid employeeId, AddAbsenceRequest request, CancellationToken ct = default);
    Task<EmployeeDto> RemoveAbsenceAsync(Guid employeeId, Guid absenceId, CancellationToken ct = default);
}

public interface IShiftService
{
    Task<IReadOnlyList<ShiftDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default);
    Task<ShiftDto> CreateAsync(SaveShiftRequest request, CancellationToken ct = default);
    Task<ShiftDto> UpdateAsync(Guid id, SaveShiftRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
