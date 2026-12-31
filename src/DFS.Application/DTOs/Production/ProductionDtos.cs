using DFS.Domain.Enums;

namespace DFS.Application.DTOs.Production;

public sealed record ProductCycleTimeDto(string ProductCode, double CycleTimeSec);

public sealed record MachineDto(
    Guid Id,
    Guid OrganizationId,
    Guid? FactoryId,
    string Code,
    string Name,
    MachineType Type,
    MachineState InitialState,
    double DefaultCycleTimeSec,
    IReadOnlyList<ProductCycleTimeDto> ProductCycleTimes,
    double SetupTimeSec,
    int Capacity,
    int RequiredOperators,
    int MinOperatorSkillLevel,
    double EnergyConsumptionKw,
    double HourlyCost,
    double MtbfHours,
    double MttrMinutes,
    double ScrapRatePercent,
    double MaintenancePeriodHours,
    IReadOnlyList<Guid> AlternativeMachineIds,
    DateTime CreatedAtUtc);

public sealed record SaveMachineRequest(
    Guid? FactoryId,
    string Code,
    string Name,
    MachineType Type,
    MachineState InitialState,
    double DefaultCycleTimeSec,
    IReadOnlyList<ProductCycleTimeDto>? ProductCycleTimes,
    double SetupTimeSec,
    int Capacity,
    int RequiredOperators,
    int MinOperatorSkillLevel,
    double EnergyConsumptionKw,
    double HourlyCost,
    double MtbfHours,
    double MttrMinutes,
    double ScrapRatePercent,
    double MaintenancePeriodHours,
    IReadOnlyList<Guid>? AlternativeMachineIds);

public sealed record MachineTemplateDto(
    string TemplateKey,
    string Name,
    MachineType Type,
    double DefaultCycleTimeSec,
    double SetupTimeSec,
    int Capacity,
    int RequiredOperators,
    int MinOperatorSkillLevel,
    double EnergyConsumptionKw,
    double HourlyCost,
    double MtbfHours,
    double MttrMinutes,
    double ScrapRatePercent,
    double MaintenancePeriodHours);

public sealed record WorkCenterDto(
    Guid Id,
    Guid OrganizationId,
    Guid? FactoryId,
    string Code,
    string Name,
    string? Description,
    int Capacity,
    int RequiredOperators,
    int InputBufferCapacity,
    int OutputBufferCapacity,
    int Priority,
    IReadOnlyList<Guid> MachineIds,
    IReadOnlyList<Guid> AlternativeWorkCenterIds,
    IReadOnlyList<Guid> ShiftIds,
    DateTime CreatedAtUtc);

public sealed record SaveWorkCenterRequest(
    Guid? FactoryId,
    string Code,
    string Name,
    string? Description,
    int Capacity,
    int RequiredOperators,
    int InputBufferCapacity,
    int OutputBufferCapacity,
    int Priority,
    IReadOnlyList<Guid>? MachineIds,
    IReadOnlyList<Guid>? AlternativeWorkCenterIds,
    IReadOnlyList<Guid>? ShiftIds);
