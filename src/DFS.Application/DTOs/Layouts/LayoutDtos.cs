using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Layouts;

public sealed record LayoutNodeDto(
    Guid Id,
    LayoutObjectType Type,
    string Code,
    string Name,
    double X,
    double Y,
    double Width,
    double Height,
    double RotationDeg,
    string? ColorHex,
    Guid? LinkedMachineId,
    Guid? LinkedWorkCenterId);

public sealed record LayoutConnectionDto(
    Guid Id,
    Guid SourceNodeId,
    Guid TargetNodeId,
    double TransportTimeSec,
    int Capacity,
    ConnectionDirection Direction,
    string? Label);

public sealed record FactoryLayoutDto(
    Guid FactoryId,
    Guid FactoryVersionId,
    string VersionTag,
    bool IsVersionLocked,
    double FactoryWidthMeters,
    double FactoryLengthMeters,
    double GridSizeMeters,
    IReadOnlyList<LayoutNodeDto> Nodes,
    IReadOnlyList<LayoutConnectionDto> Connections,
    DateTime UpdatedAtUtc);

public sealed record SaveLayoutRequest(
    Guid? FactoryVersionId,
    double GridSizeMeters,
    IReadOnlyList<LayoutNodeDto> Nodes,
    IReadOnlyList<LayoutConnectionDto> Connections);
