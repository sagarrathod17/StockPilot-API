using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Brands;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/brands")]
[Authorize]
[Tags("Brands")]
public class BrandsController : ControllerBase
{
    private readonly IBrandService _brandService;

    public BrandsController(IBrandService brandService)
    {
        _brandService = brandService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _brandService.GetAllAsync(query);
        return Ok(ApiResponse<List<BrandDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var brand = await _brandService.GetByIdAsync(id);
        return Ok(ApiResponse<BrandDto>.Ok(brand));
    }

    [HttpPost]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Create([FromBody] CreateBrandDto dto)
    {
        var created = await _brandService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<BrandDto>.Ok(created, "Brand created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateBrandDto dto)
    {
        var updated = await _brandService.UpdateAsync(id, dto);
        return Ok(ApiResponse<BrandDto>.Ok(updated, "Brand updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _brandService.DeleteAsync(id);
        return Ok(ApiResponse.Ok("Brand deleted."));
    }
}
