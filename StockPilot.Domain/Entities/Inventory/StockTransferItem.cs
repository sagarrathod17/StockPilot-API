using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Domain.Entities.Inventory;

/// <summary>Maps to DTL_StockTransferItem — line item in a stock transfer</summary>
public class StockTransferItem : BaseEntity
{
    public int StockTransferId { get; set; }
    public StockTransfer StockTransfer { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal RequestedQuantity { get; set; }
    public decimal DispatchedQuantity { get; set; } = 0;
    public decimal ReceivedQuantity { get; set; } = 0;
    public decimal RejectedQuantity { get; set; } = 0;

    public string? Notes { get; set; }
}
