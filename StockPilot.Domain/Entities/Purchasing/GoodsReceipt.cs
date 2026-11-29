using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;

namespace StockPilot.Domain.Entities.Purchasing;

/// <summary>
/// Maps to TRN_GoodsReceipt
/// Created against an approved PurchaseOrder.
/// Stock is ONLY increased when Status = Confirmed and IsProcessed = true.
/// IsProcessed is an idempotency guard — once true, cannot be confirmed again.
/// </summary>
public class GoodsReceipt : BaseEntity
{
    public string ReceiptNumber { get; set; } = string.Empty;  // e.g. GR-20241201-001

    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public GoodsReceiptStatus Status { get; set; } = GoodsReceiptStatus.Draft;

    public DateTime ReceiptDate { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }

    /// <summary>
    /// Idempotency guard. Set to true when stock has been updated.
    /// Once true, this receipt CANNOT be confirmed again.
    /// </summary>
    public bool IsProcessed { get; set; } = false;
    public DateTime? ProcessedAt { get; set; }

    public string? ConfirmedBy { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    // Navigation
    public ICollection<GoodsReceiptItem> Items { get; set; } = [];
}
