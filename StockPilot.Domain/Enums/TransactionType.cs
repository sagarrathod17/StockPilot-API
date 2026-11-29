namespace StockPilot.Domain.Enums;

public enum TransactionType
{
    StockIn = 1,
    StockOut = 2,
    Adjustment = 3,
    TransferOut = 4,
    TransferIn = 5,
    PurchaseReceipt = 6,
    SalesDeduction = 7,
    ReturnIn = 8,
    ReturnOut = 9,
    OpeningBalance = 10
}
