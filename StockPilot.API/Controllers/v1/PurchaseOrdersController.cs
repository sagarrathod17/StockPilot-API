using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.PurchaseOrders;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/purchase-orders")]
[Authorize]
[Tags("Purchase Orders")]
public class PurchaseOrdersController : ControllerBase
{
    private readonly IPurchaseOrderService _poService;

    public PurchaseOrdersController(IPurchaseOrderService poService)
    {
        _poService = poService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _poService.GetAllAsync(query);
        return Ok(ApiResponse<List<PurchaseOrderDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _poService.GetByIdAsync(id);
        return Ok(ApiResponse<PurchaseOrderDto>.Ok(item));
    }

    [HttpPost]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager,Accountant")]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseOrderDto dto)
    {
        var created = await _poService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<PurchaseOrderDto>.Ok(created, "Purchase order created."));
    }

    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager,Accountant")]
    public async Task<IActionResult> Submit(int id)
    {
        var result = await _poService.SubmitAsync(id);
        return Ok(ApiResponse<PurchaseOrderDto>.Ok(result, "Purchase order submitted."));
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Super Admin,Admin,Accountant")]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _poService.ApproveAsync(id);
        return Ok(ApiResponse<PurchaseOrderDto>.Ok(result, "Purchase order approved."));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Super Admin,Admin,Accountant")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _poService.CancelAsync(id);
        return Ok(ApiResponse<PurchaseOrderDto>.Ok(result, "Purchase order cancelled."));
    }
}
