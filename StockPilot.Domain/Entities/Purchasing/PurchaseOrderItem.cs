using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Domain.Entities.Purchasing;

/// <summary>Maps to DTL_PurchaseOrderItem</summary>
public class PurchaseOrderItem : BaseEntity
{
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal OrderedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; } = 0;    // Cumulative across all receipts
    public decimal UnitCost { get; set; }
    public decimal TaxPercent { get; set; } = 0;
    public decimal DiscountPercent { get; set; } = 0;
    public decimal LineTotal { get; set; }

    public decimal PendingQuantity => OrderedQuantity - ReceivedQuantity;

    public string? Notes { get; set; }
}
