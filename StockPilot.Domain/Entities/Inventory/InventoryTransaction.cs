using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;

namespace StockPilot.Domain.Entities.Inventory;

/// <summary>
/// Maps to TRN_InventoryTransaction
/// The immutable ledger of every stock movement. Never delete records.
/// </summary>
public class InventoryTransaction : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public TransactionType TransactionType { get; set; }

    /// <summary>Positive = IN, Negative = OUT</summary>
    public decimal Quantity { get; set; }

    public decimal UnitCost { get; set; }
    public decimal TotalCost => Quantity * UnitCost;

    /// <summary>Balance after this transaction</summary>
    public decimal BalanceAfter { get; set; }

    /// <summary>Reference to the source document (PO number, transfer ID, etc.)</summary>
    public string? ReferenceType { get; set; }  // e.g. "PurchaseOrder", "StockTransfer"
    public int? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; } // Human-readable ref

    public string? Notes { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
}
