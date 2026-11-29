using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;

namespace StockPilot.Domain.Entities.Inventory;

/// <summary>
/// Maps to TRN_InventoryBalance
/// Tracks the CURRENT stock level per product per warehouse.
/// Updated atomically with every inventory transaction.
/// Uses optimistic concurrency (RowVersion) to prevent race conditions.
/// </summary>
public class InventoryBalance : BaseEntity
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    /// <summary>Current available quantity</summary>
    public decimal QuantityOnHand { get; set; } = 0;

    /// <summary>Quantity reserved by sales orders not yet shipped</summary>
    public decimal QuantityReserved { get; set; } = 0;

    /// <summary>Available = OnHand - Reserved</summary>
    public decimal QuantityAvailable => QuantityOnHand - QuantityReserved;

    /// <summary>Weighted average cost per unit (recalculated on each receipt)</summary>
    public decimal AverageCost { get; set; } = 0;

    /// <summary>Total inventory value = QuantityOnHand * AverageCost</summary>
    public decimal TotalValue => QuantityOnHand * AverageCost;

    /// <summary>EF Core optimistic concurrency token — prevents race conditions on stock updates</summary>
    public byte[]? RowVersion { get; set; }
}
