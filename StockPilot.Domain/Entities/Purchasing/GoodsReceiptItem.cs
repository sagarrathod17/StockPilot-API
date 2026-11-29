using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Domain.Entities.Purchasing;

/// <summary>Maps to DTL_GoodsReceiptItem</summary>
public class GoodsReceiptItem : BaseEntity
{
    public int GoodsReceiptId { get; set; }
    public GoodsReceipt GoodsReceipt { get; set; } = null!;

    public int PurchaseOrderItemId { get; set; }
    public PurchaseOrderItem PurchaseOrderItem { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal ReceivedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; } = 0;
    public decimal AcceptedQuantity => ReceivedQuantity - RejectedQuantity;

    public decimal UnitCost { get; set; }

    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }
}
