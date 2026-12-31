using DFS.Application.DTOs.Production;

namespace DFS.Application.Interfaces;

public interface IMachineService
{
    IReadOnlyList<MachineTemplateDto> GetLibraryTemplates();
    Task<IReadOnlyList<MachineDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default);
    Task<MachineDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<MachineDto> CreateAsync(SaveMachineRequest request, CancellationToken ct = default);
    Task<MachineDto> UpdateAsync(Guid id, SaveMachineRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IWorkCenterService
{
    Task<IReadOnlyList<WorkCenterDto>> GetAllAsync(Guid? factoryId = null, CancellationToken ct = default);
    Task<WorkCenterDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<WorkCenterDto> CreateAsync(SaveWorkCenterRequest request, CancellationToken ct = default);
    Task<WorkCenterDto> UpdateAsync(Guid id, SaveWorkCenterRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
