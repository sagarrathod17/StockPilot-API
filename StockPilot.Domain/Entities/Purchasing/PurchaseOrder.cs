using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;

namespace StockPilot.Domain.Entities.Purchasing;

/// <summary>Maps to TRN_PurchaseOrder</summary>
public class PurchaseOrder : BaseEntity
{
    public string PONumber { get; set; } = string.Empty;    // Auto-generated e.g. PO-20241201-001

    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }

    // Financials
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }

    // Approval workflow
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public string? RejectionReason { get; set; }

    /// <summary>Concurrency token — protects against double-approval</summary>
    public byte[]? RowVersion { get; set; }

    // Navigation
    public ICollection<PurchaseOrderItem> Items { get; set; } = [];
    public ICollection<GoodsReceipt> GoodsReceipts { get; set; } = [];
}
