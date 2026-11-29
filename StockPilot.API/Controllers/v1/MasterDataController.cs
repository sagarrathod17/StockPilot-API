using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Masters;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/masters")]
[Authorize]
[Tags("Master Data")]
public class MasterDataController : ControllerBase
{
    private readonly IMasterDataService _masterDataService;

    public MasterDataController(IMasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet("countries")]
    public async Task<IActionResult> GetCountries() =>
        Ok(ApiResponse<List<CountryDto>>.Ok(await _masterDataService.GetCountriesAsync()));

    [HttpPost("countries")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> CreateCountry([FromBody] CreateCountryDto dto) =>
        Ok(ApiResponse<CountryDto>.Ok(await _masterDataService.CreateCountryAsync(dto), "Country created."));

    [HttpGet("countries/{countryId:int}/states")]
    public async Task<IActionResult> GetStates(int countryId) =>
        Ok(ApiResponse<List<StateDto>>.Ok(await _masterDataService.GetStatesByCountryAsync(countryId)));

    [HttpPost("states")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> CreateState([FromBody] CreateStateDto dto) =>
        Ok(ApiResponse<StateDto>.Ok(await _masterDataService.CreateStateAsync(dto), "State created."));

    [HttpGet("states/{stateId:int}/cities")]
    public async Task<IActionResult> GetCities(int stateId) =>
        Ok(ApiResponse<List<CityDto>>.Ok(await _masterDataService.GetCitiesByStateAsync(stateId)));

    [HttpPost("cities")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> CreateCity([FromBody] CreateCityDto dto) =>
        Ok(ApiResponse<CityDto>.Ok(await _masterDataService.CreateCityAsync(dto), "City created."));

    [HttpGet("units-of-measure")]
    public async Task<IActionResult> GetUnitsOfMeasure() =>
        Ok(ApiResponse<List<UnitOfMeasureDto>>.Ok(await _masterDataService.GetUnitsOfMeasureAsync()));

    [HttpPost("units-of-measure")]
    [Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> CreateUnitOfMeasure([FromBody] CreateUnitOfMeasureDto dto) =>
        Ok(ApiResponse<UnitOfMeasureDto>.Ok(await _masterDataService.CreateUnitOfMeasureAsync(dto), "Unit created."));
}
