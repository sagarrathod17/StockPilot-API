using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Users;
using StockPilot.Application.Services;

namespace StockPilot.API.Controllers.v1;

[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = "Super Admin,Admin")]
[Tags("Users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] QueryParameters query)
    {
        var result = await _userService.GetAllAsync(query);
        return Ok(ApiResponse<List<UserDto>>.Ok(result.Items, result.Pagination));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id) =>
        Ok(ApiResponse<UserDto>.Ok(await _userService.GetByIdAsync(id)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        var created = await _userService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<UserDto>.Ok(created, "User created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto dto) =>
        Ok(ApiResponse<UserDto>.Ok(await _userService.UpdateAsync(id, dto), "User updated."));

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] QueryParameters query)
    {
        var result = await _userService.GetAuditLogsAsync(query);
        return Ok(ApiResponse<List<AuditLogDto>>.Ok(result.Items, result.Pagination));
    }
}
