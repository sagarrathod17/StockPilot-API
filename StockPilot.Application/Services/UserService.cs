using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Users;
using StockPilot.Domain.Entities.Identity;

namespace StockPilot.Application.Services;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetAllAsync(QueryParameters query);
    Task<UserDto> GetByIdAsync(Guid id);
    Task<UserDto> CreateAsync(CreateUserDto dto);
    Task<UserDto> UpdateAsync(Guid id, UpdateUserDto dto);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(QueryParameters query);
}

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IApplicationDbContext _context;
    private readonly IAuditService _auditService;

    public UserService(
        UserManager<ApplicationUser> userManager,
        IApplicationDbContext context,
        IAuditService auditService)
    {
        _userManager = userManager;
        _context = context;
        _auditService = auditService;
    }

    public async Task<PagedResult<UserDto>> GetAllAsync(QueryParameters query)
    {
        var q = _userManager.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(u =>
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term));
        }

        var totalCount = await q.CountAsync();
        var users = await q.OrderBy(u => u.FirstName).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        var dtos = new List<UserDto>();
        foreach (var u in users)
        {
            var roles = (await _userManager.GetRolesAsync(u)).ToList();
            dtos.Add(new UserDto
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FirstName = u.FirstName,
                LastName = u.LastName,
                FullName = u.FullName,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                Roles = roles
            });
        }

        return new PagedResult<UserDto>
        {
            Items = dtos,
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<UserDto> GetByIdAsync(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), id);
        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            Roles = roles
        };
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto)
    {
        if (await _userManager.FindByEmailAsync(dto.Email) != null)
            throw new ConflictException($"A user with email '{dto.Email}' already exists.");

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            EmailConfirmed = true,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "User", result.Errors.Select(e => e.Description).ToArray() }
            });
        }

        if (dto.Roles.Count > 0)
            await _userManager.AddToRolesAsync(user, dto.Roles);

        await _auditService.LogAsync("Create", nameof(ApplicationUser), user.Id.ToString(), newValues: new { user.Email, dto.Roles });
        return await GetByIdAsync(user.Id);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString())
            ?? throw new NotFoundException(nameof(ApplicationUser), id);

        user.FirstName = dto.FirstName;
        user.LastName = dto.LastName;
        user.IsActive = dto.IsActive;
        await _userManager.UpdateAsync(user);

        var existingRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, existingRoles);
        if (dto.Roles.Count > 0)
            await _userManager.AddToRolesAsync(user, dto.Roles);

        await _auditService.LogAsync("Update", nameof(ApplicationUser), user.Id.ToString(), newValues: new { user.IsActive, dto.Roles });
        return await GetByIdAsync(user.Id);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(QueryParameters query)
    {
        var q = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(a =>
                a.Action.ToLower().Contains(term) ||
                a.EntityType.ToLower().Contains(term) ||
                (a.UserName != null && a.UserName.ToLower().Contains(term)));
        }

        var totalCount = await q.CountAsync();
        var items = await q.OrderByDescending(a => a.CreatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                UserName = a.UserName,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                IpAddress = a.IpAddress,
                CreatedAt = a.CreatedAt,
                IsSuccess = a.IsSuccess
            })
            .ToListAsync();

        return new PagedResult<AuditLogDto>
        {
            Items = items,
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }
}
