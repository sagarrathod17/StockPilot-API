namespace StockPilot.Domain.Enums;

public enum TransferStatus
{
    Pending = 1,
    Approved = 2,
    Dispatched = 3,
    PartiallyReceived = 4,
    Completed = 5,
    Cancelled = 6
}
