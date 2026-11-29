using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;

namespace StockPilot.Domain.Entities.Inventory;

/// <summary>Maps to TRN_StockTransfer — header record</summary>
public class StockTransfer : BaseEntity
{
    public string TransferNumber { get; set; } = string.Empty;  // Auto-generated e.g. TRF-20241201-001

    public int SourceWarehouseId { get; set; }
    public Warehouse SourceWarehouse { get; set; } = null!;

    public int DestinationWarehouseId { get; set; }
    public Warehouse DestinationWarehouse { get; set; } = null!;

    public TransferStatus Status { get; set; } = TransferStatus.Pending;

    public string? Notes { get; set; }
    public string? RejectionReason { get; set; }

    // Timestamps for lifecycle events
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public string? DispatchedBy { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public string? ReceivedBy { get; set; }
    public DateTime? CompletedAt { get; set; }

    public DateTime TransferDate { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<StockTransferItem> Items { get; set; } = [];
}
