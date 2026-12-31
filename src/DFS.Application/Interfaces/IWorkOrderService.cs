using DFS.Application.DTOs.Production;
using DFS.Domain.Enums;

namespace DFS.Application.Interfaces;

public interface IWorkOrderService
{
    Task<IReadOnlyList<WorkOrderDto>> GetAllAsync(Guid? factoryId = null, PriorityRule? sortByRule = null, CancellationToken ct = default);
    Task<WorkOrderDto> CreateAsync(SaveWorkOrderRequest request, CancellationToken ct = default);
    Task<WorkOrderDto> UpdateAsync(Guid id, SaveWorkOrderRequest request, CancellationToken ct = default);
    Task<WorkOrderDto> ChangeStatusAsync(Guid id, WorkOrderStatus newStatus, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
