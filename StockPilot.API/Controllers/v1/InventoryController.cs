using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Inventory;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/inventory")]
[Authorize]
[Tags("Inventory")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetBalances([FromQuery] InventoryQueryParameters query)
    {
        var result = await _inventoryService.GetBalancesAsync(query);
        return Ok(ApiResponse<List<InventoryBalanceDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        var items = await _inventoryService.GetByProductIdAsync(productId);
        return Ok(ApiResponse<List<InventoryBalanceDto>>.Ok(items));
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions([FromQuery] TransactionQueryParameters query)
    {
        var result = await _inventoryService.GetTransactionsAsync(query);
        return Ok(ApiResponse<List<InventoryTransactionDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpPost("stock-in")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager,Employee")]
    public async Task<IActionResult> StockIn([FromBody] StockMovementRequestDto request)
    {
        var result = await _inventoryService.StockInAsync(request);
        return Ok(ApiResponse<InventoryBalanceDto>.Ok(result, "Stock in recorded."));
    }

    [HttpPost("stock-out")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager,Employee")]
    public async Task<IActionResult> StockOut([FromBody] StockMovementRequestDto request)
    {
        var result = await _inventoryService.StockOutAsync(request);
        return Ok(ApiResponse<InventoryBalanceDto>.Ok(result, "Stock out recorded."));
    }

    [HttpPost("adjustment")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Adjust([FromBody] StockAdjustmentRequestDto request)
    {
        var result = await _inventoryService.AdjustStockAsync(request);
        return Ok(ApiResponse<InventoryBalanceDto>.Ok(result, "Stock adjustment recorded."));
    }
}
