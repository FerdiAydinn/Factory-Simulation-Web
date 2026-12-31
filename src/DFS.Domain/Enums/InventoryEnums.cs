namespace DFS.Domain.Enums;

public enum MaterialType
{
    RawMaterial = 1,
    SemiFinished = 2,
    FinishedGood = 3,
    Auxiliary = 4,
    Consumable = 5,
    SparePart = 6
}

public enum StockMovementType
{
    Inbound = 1,
    Outbound = 2,
    ProductionConsumption = 3,
    ProductionOutput = 4,
    Adjustment = 5
}
