using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Sales;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/sales")]
[Authorize]
[Tags("Sales")]
public class SalesController : ControllerBase
{
    private readonly ISalesService _salesService;

    public SalesController(ISalesService salesService)
    {
        _salesService = salesService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _salesService.GetAllAsync(query);
        return Ok(ApiResponse<List<SalesOrderDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _salesService.GetByIdAsync(id);
        return Ok(ApiResponse<SalesOrderDto>.Ok(item));
    }

    [HttpPost]
    [Authorize(Roles = "Super Admin,Admin,Employee,Accountant")]
    public async Task<IActionResult> Create([FromBody] CreateSalesOrderDto dto)
    {
        var created = await _salesService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<SalesOrderDto>.Ok(created, "Sales order created."));
    }

    [HttpPost("{id:int}/confirm")]
    [Authorize(Roles = "Super Admin,Admin,Employee,Accountant")]
    public async Task<IActionResult> Confirm(int id)
    {
        var result = await _salesService.ConfirmAsync(id);
        return Ok(ApiResponse<SalesOrderDto>.Ok(result, "Sales order confirmed and stock deducted."));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Super Admin,Admin,Employee,Accountant")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _salesService.CancelAsync(id);
        return Ok(ApiResponse<SalesOrderDto>.Ok(result, "Sales order cancelled."));
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers() =>
        Ok(ApiResponse<List<CustomerDto>>.Ok(await _salesService.GetCustomersAsync()));

    [HttpPost("customers")]
    [Authorize(Roles = "Super Admin,Admin,Employee,Accountant")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerDto dto) =>
        Ok(ApiResponse<CustomerDto>.Ok(await _salesService.CreateCustomerAsync(dto), "Customer created."));
}
