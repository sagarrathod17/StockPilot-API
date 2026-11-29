using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Suppliers;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/suppliers")]
[Authorize]
[Tags("Suppliers")]
public class SuppliersController : ControllerBase
{
    private readonly ISupplierService _supplierService;

    public SuppliersController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _supplierService.GetAllAsync(query);
        return Ok(ApiResponse<List<SupplierDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _supplierService.GetByIdAsync(id);
        return Ok(ApiResponse<SupplierDto>.Ok(item));
    }

    [HttpPost]
    [Authorize(Roles = "Super Admin,Admin,Accountant")]
    public async Task<IActionResult> Create([FromBody] CreateSupplierDto dto)
    {
        var created = await _supplierService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<SupplierDto>.Ok(created, "Supplier created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Super Admin,Admin,Accountant")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSupplierDto dto)
    {
        var updated = await _supplierService.UpdateAsync(id, dto);
        return Ok(ApiResponse<SupplierDto>.Ok(updated, "Supplier updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _supplierService.DeleteAsync(id);
        return Ok(ApiResponse.Ok("Supplier deleted."));
    }
}
