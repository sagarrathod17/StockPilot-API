using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.DTOs.Masters;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Services;

public interface IMasterDataService
{
    Task<List<CountryDto>> GetCountriesAsync();
    Task<CountryDto> CreateCountryAsync(CreateCountryDto dto);
    Task<List<StateDto>> GetStatesByCountryAsync(int countryId);
    Task<StateDto> CreateStateAsync(CreateStateDto dto);
    Task<List<CityDto>> GetCitiesByStateAsync(int stateId);
    Task<CityDto> CreateCityAsync(CreateCityDto dto);
    Task<List<UnitOfMeasureDto>> GetUnitsOfMeasureAsync();
    Task<UnitOfMeasureDto> CreateUnitOfMeasureAsync(CreateUnitOfMeasureDto dto);
}

public class MasterDataService : IMasterDataService
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;

    public MasterDataService(
        IApplicationDbContext context,
        IMapper mapper,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<List<CountryDto>> GetCountriesAsync()
    {
        var list = await _context.Countries.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return _mapper.Map<List<CountryDto>>(list);
    }

    public async Task<CountryDto> CreateCountryAsync(CreateCountryDto dto)
    {
        if (await _context.Countries.AnyAsync(c => c.Code == dto.Code))
            throw new ConflictException($"Country code '{dto.Code}' already exists.");

        var entity = _mapper.Map<Country>(dto);
        entity.CreatedBy = _currentUserService.UserId ?? "system";
        _context.Countries.Add(entity);
        await _context.SaveChangesAsync();
        return _mapper.Map<CountryDto>(entity);
    }

    public async Task<List<StateDto>> GetStatesByCountryAsync(int countryId)
    {
        var list = await _context.States
            .AsNoTracking()
            .Include(s => s.Country)
            .Where(s => s.CountryId == countryId)
            .OrderBy(s => s.Name)
            .ToListAsync();
        return _mapper.Map<List<StateDto>>(list);
    }

    public async Task<StateDto> CreateStateAsync(CreateStateDto dto)
    {
        if (!await _context.Countries.AnyAsync(c => c.Id == dto.CountryId))
            throw new NotFoundException(nameof(Country), dto.CountryId);

        var entity = _mapper.Map<State>(dto);
        entity.CreatedBy = _currentUserService.UserId ?? "system";
        _context.States.Add(entity);
        await _context.SaveChangesAsync();

        var loaded = await _context.States.Include(s => s.Country).FirstAsync(s => s.Id == entity.Id);
        return _mapper.Map<StateDto>(loaded);
    }

    public async Task<List<CityDto>> GetCitiesByStateAsync(int stateId)
    {
        var list = await _context.Cities
            .AsNoTracking()
            .Include(c => c.State)
            .Where(c => c.StateId == stateId)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return _mapper.Map<List<CityDto>>(list);
    }

    public async Task<CityDto> CreateCityAsync(CreateCityDto dto)
    {
        if (!await _context.States.AnyAsync(s => s.Id == dto.StateId))
            throw new NotFoundException(nameof(State), dto.StateId);

        var entity = _mapper.Map<City>(dto);
        entity.CreatedBy = _currentUserService.UserId ?? "system";
        _context.Cities.Add(entity);
        await _context.SaveChangesAsync();

        var loaded = await _context.Cities.Include(c => c.State).FirstAsync(c => c.Id == entity.Id);
        return _mapper.Map<CityDto>(loaded);
    }

    public async Task<List<UnitOfMeasureDto>> GetUnitsOfMeasureAsync()
    {
        var list = await _context.UnitsOfMeasure.AsNoTracking().OrderBy(u => u.Name).ToListAsync();
        return _mapper.Map<List<UnitOfMeasureDto>>(list);
    }

    public async Task<UnitOfMeasureDto> CreateUnitOfMeasureAsync(CreateUnitOfMeasureDto dto)
    {
        var entity = _mapper.Map<UnitOfMeasure>(dto);
        entity.CreatedBy = _currentUserService.UserId ?? "system";
        _context.UnitsOfMeasure.Add(entity);
        await _context.SaveChangesAsync();
        return _mapper.Map<UnitOfMeasureDto>(entity);
    }
}
