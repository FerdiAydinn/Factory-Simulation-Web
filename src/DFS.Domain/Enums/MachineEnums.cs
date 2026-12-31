namespace DFS.Domain.Enums;

/// <summary>
/// Simülasyon motoru ve makine yönetiminde kullanılan 9 makine durumu.
/// </summary>
public enum MachineState
{
    Idle = 1,
    Running = 2,
    Setup = 3,
    Failed = 4,
    Maintenance = 5,
    Off = 6,
    WaitingMaterial = 7,
    Blocked = 8,
    WaitingOperator = 9
}

public enum MachineType
{
    CNC = 1,
    Press = 2,
    WeldingRobot = 3,
    AssemblyStation = 4,
    InjectionMolding = 5,
    Packaging = 6,
    QualityTester = 7,
    HeatTreatment = 8,
    Custom = 99
}
