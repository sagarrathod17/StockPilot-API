using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Transfers;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/transfers")]
[Authorize]
[Tags("Stock Transfers")]
public class TransfersController : ControllerBase
{
    private readonly IStockTransferService _transferService;

    public TransfersController(IStockTransferService transferService)
    {
        _transferService = transferService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _transferService.GetAllAsync(query);
        return Ok(ApiResponse<List<StockTransferDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _transferService.GetByIdAsync(id);
        return Ok(ApiResponse<StockTransferDto>.Ok(item));
    }

    [HttpPost]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Create([FromBody] CreateStockTransferDto dto)
    {
        var created = await _transferService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<StockTransferDto>.Ok(created, "Stock transfer created."));
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _transferService.ApproveAsync(id);
        return Ok(ApiResponse<StockTransferDto>.Ok(result, "Stock transfer approved."));
    }

    [HttpPost("{id:int}/dispatch")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Dispatch(int id)
    {
        var result = await _transferService.DispatchAsync(id);
        return Ok(ApiResponse<StockTransferDto>.Ok(result, "Stock transfer dispatched."));
    }

    [HttpPost("{id:int}/receive")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Receive(int id, [FromBody] ReceiveTransferDto dto)
    {
        var result = await _transferService.ReceiveAsync(id, dto);
        return Ok(ApiResponse<StockTransferDto>.Ok(result, "Stock transfer received."));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Super Admin,Admin,Warehouse Manager")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _transferService.CancelAsync(id);
        return Ok(ApiResponse<StockTransferDto>.Ok(result, "Stock transfer cancelled."));
    }
}
