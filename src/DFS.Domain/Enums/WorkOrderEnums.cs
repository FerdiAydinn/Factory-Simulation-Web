namespace DFS.Domain.Enums;

public enum PriorityRule
{
    FIFO = 1,
    LIFO = 2,
    EDD = 3,
    SPT = 4,
    Manual = 5
}

public enum WorkOrderStatus
{
    Planned = 1,
    Released = 2,
    InProgress = 3,
    Paused = 4,
    Completed = 5,
    Cancelled = 6
}
