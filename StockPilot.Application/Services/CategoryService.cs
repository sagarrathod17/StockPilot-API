using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Categories;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Services;

public interface ICategoryService
{
    Task<PagedResult<CategoryDto>> GetAllAsync(QueryParameters query);
    Task<CategoryDto> GetByIdAsync(int id);
    Task<CategoryDto> CreateAsync(CreateCategoryDto dto);
    Task<CategoryDto> UpdateAsync(int id, UpdateCategoryDto dto);
    Task DeleteAsync(int id);
}

public class CategoryService : ICategoryService
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public CategoryService(
        IApplicationDbContext context,
        IMapper mapper,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _mapper = mapper;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<CategoryDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.Categories
            .AsNoTracking()
            .Include(c => c.ParentCategory)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(c => c.Name.ToLower().Contains(term));
        }

        q = query.SortDescending ? q.OrderByDescending(c => c.Name) : q.OrderBy(c => c.Name);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<CategoryDto>
        {
            Items = _mapper.Map<List<CategoryDto>>(items),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<CategoryDto> GetByIdAsync(int id)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .Include(c => c.ParentCategory)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException(nameof(Category), id);

        return _mapper.Map<CategoryDto>(category);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryDto dto)
    {
        if (dto.ParentCategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == dto.ParentCategoryId.Value))
            throw new NotFoundException(nameof(Category), dto.ParentCategoryId.Value);

        var category = _mapper.Map<Category>(dto);
        category.CreatedBy = _currentUserService.UserId ?? "system";
        category.CreatedAt = DateTime.UtcNow;

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(Category), category.Id.ToString(), newValues: new { category.Name });

        return await GetByIdAsync(category.Id);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryDto dto)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException(nameof(Category), id);

        if (dto.ParentCategoryId == id)
            throw new ValidationException("ParentCategoryId", "A category cannot be its own parent.");

        if (dto.ParentCategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == dto.ParentCategoryId.Value))
            throw new NotFoundException(nameof(Category), dto.ParentCategoryId.Value);

        _mapper.Map(dto, category);
        category.UpdatedBy = _currentUserService.UserId ?? "system";
        category.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Update", nameof(Category), category.Id.ToString(), newValues: new { category.Name });

        return await GetByIdAsync(category.Id);
    }

    public async Task DeleteAsync(int id)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException(nameof(Category), id);

        if (await _context.Products.AnyAsync(p => p.CategoryId == id))
            throw new ConflictException("Cannot delete category because it has assigned products.");

        if (await _context.Categories.AnyAsync(c => c.ParentCategoryId == id))
            throw new ConflictException("Cannot delete category because it has child categories.");

        category.IsDeleted = true;
        category.DeletedAt = DateTime.UtcNow;
        category.DeletedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Delete", nameof(Category), category.Id.ToString(), oldValues: new { category.Name });
    }
}
