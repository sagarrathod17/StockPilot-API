using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.GoodsReceipts;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/goods-receipts")]
[Authorize]
[Tags("Goods Receipts")]
public class GoodsReceiptsController : ControllerBase
{
    private readonly IGoodsReceiptService _grService;

    public GoodsReceiptsController(IGoodsReceiptService grService)
    {
        _grService = grService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _grService.GetAllAsync(query);
        return Ok(ApiResponse<List<GoodsReceiptDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _grService.GetByIdAsync(id);
        return Ok(ApiResponse<GoodsReceiptDto>.Ok(item));
    }

    [HttpPost]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Create([FromBody] CreateGoodsReceiptDto dto)
    {
        var created = await _grService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<GoodsReceiptDto>.Ok(created, "Goods receipt created."));
    }

    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Confirm(int id)
    {
        var result = await _grService.ConfirmAsync(id);
        return Ok(ApiResponse<GoodsReceiptDto>.Ok(result, "Goods receipt confirmed and inventory updated."));
    }
}
