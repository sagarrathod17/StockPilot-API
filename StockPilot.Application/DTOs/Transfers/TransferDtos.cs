using StockPilot.Application.Common.Models;
using StockPilot.Domain.Enums;

namespace StockPilot.Application.DTOs.Transfers;

public class StockTransferDto
{
    public int Id { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public int SourceWarehouseId { get; set; }
    public string SourceWarehouseName { get; set; } = string.Empty;
    public int DestinationWarehouseId { get; set; }
    public string DestinationWarehouseName { get; set; } = string.Empty;
    public TransferStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public string? Notes { get; set; }
    public DateTime TransferDate { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<StockTransferItemDto> Items { get; set; } = [];
}

public class StockTransferItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal RequestedQuantity { get; set; }
    public decimal DispatchedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public string? Notes { get; set; }
}

public class CreateStockTransferDto
{
    public int SourceWarehouseId { get; set; }
    public int DestinationWarehouseId { get; set; }
    public string? Notes { get; set; }
    public List<CreateStockTransferItemDto> Items { get; set; } = [];
}

public class CreateStockTransferItemDto
{
    public int ProductId { get; set; }
    public decimal RequestedQuantity { get; set; }
    public string? Notes { get; set; }
}

public class ReceiveTransferDto
{
    public string? Notes { get; set; }
    public List<ReceiveTransferItemDto> Items { get; set; } = [];
}

public class ReceiveTransferItemDto
{
    public int StockTransferItemId { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
}
