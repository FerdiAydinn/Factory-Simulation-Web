using DFS.Application.DTOs.Factories;

namespace DFS.Application.Interfaces;

public interface IFactoryService
{
    Task<IReadOnlyList<FactoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<FactoryDto> GetByIdAsync(Guid factoryId, CancellationToken ct = default);
    Task<FactoryDto> CreateAsync(CreateFactoryRequest request, CancellationToken ct = default);
    Task<FactoryDto> UpdateAsync(Guid factoryId, UpdateFactoryRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid factoryId, CancellationToken ct = default);

    Task<IReadOnlyList<FactoryVersionDto>> GetVersionsAsync(Guid factoryId, CancellationToken ct = default);
    Task<FactoryVersionDto> CreateVersionAsync(Guid factoryId, CreateFactoryVersionRequest request, CancellationToken ct = default);
    Task<FactoryVersionDto> LockVersionAsync(Guid factoryId, Guid versionId, CancellationToken ct = default);
    Task<FactoryDto> SetActiveVersionAsync(Guid factoryId, Guid versionId, CancellationToken ct = default);
    Task<FactoryReadinessDto> GetReadinessAsync(Guid factoryId, CancellationToken ct = default);
}
