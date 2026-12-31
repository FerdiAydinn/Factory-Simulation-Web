using DFS.Application.DTOs.Layouts;

namespace DFS.Application.Interfaces;

public interface ILayoutService
{
    Task<FactoryLayoutDto> GetLayoutAsync(Guid factoryId, Guid? versionId = null, CancellationToken ct = default);
    Task<FactoryLayoutDto> SaveLayoutAsync(Guid factoryId, SaveLayoutRequest request, CancellationToken ct = default);
}
