using StockPilot.Application.Common.Models;
using StockPilot.Domain.Enums;

namespace StockPilot.Application.DTOs.Inventory;

public class InventoryBalanceDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public decimal QuantityOnHand { get; set; }
    public decimal QuantityReserved { get; set; }
    public decimal QuantityAvailable { get; set; }
    public decimal AverageCost { get; set; }
    public decimal TotalValue { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsLowStock => QuantityOnHand > 0 && QuantityOnHand <= ReorderLevel;
    public bool IsOutOfStock => QuantityOnHand <= 0;
}

public class InventoryTransactionDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public TransactionType TransactionType { get; set; }
    public string TransactionTypeName => TransactionType.ToString();
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? ReferenceType { get; set; }
    public int? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTime TransactionDate { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
}

public class StockMovementRequestDto
{
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitCost { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public class StockAdjustmentRequestDto
{
    public int ProductId { get; set; }
    public int WarehouseId { get; set; }
    public AdjustmentType AdjustmentType { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitCost { get; set; }
    public string? Notes { get; set; }
}

public class InventoryQueryParameters : QueryParameters
{
    public int? WarehouseId { get; set; }
    public int? ProductId { get; set; }
    public bool? LowStockOnly { get; set; }
    public bool? OutOfStockOnly { get; set; }
}

public class TransactionQueryParameters : QueryParameters
{
    public int? WarehouseId { get; set; }
    public int? ProductId { get; set; }
    public TransactionType? TransactionType { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}
