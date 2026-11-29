using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Reports;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/reports")]
[Authorize(Roles = "Super Admin,Admin,Warehouse Manager,Accountant")]
[Tags("Reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("inventory-valuation")]
    public async Task<IActionResult> InventoryValuation([FromQuery] ReportFilterDto filter) =>
        Ok(ApiResponse<List<InventoryValuationReportDto>>.Ok(await _reportService.GetInventoryValuationAsync(filter)));

    [HttpGet("purchases")]
    public async Task<IActionResult> Purchases([FromQuery] ReportFilterDto filter) =>
        Ok(ApiResponse<List<PurchaseReportDto>>.Ok(await _reportService.GetPurchaseReportAsync(filter)));

    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] ReportFilterDto filter) =>
        Ok(ApiResponse<List<SalesReportDto>>.Ok(await _reportService.GetSalesReportAsync(filter)));
}
