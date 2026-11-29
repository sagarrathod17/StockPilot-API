using Microsoft.AspNetCore.Identity;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.DTOs.Auth;
using StockPilot.Domain.Entities.Identity;

namespace StockPilot.Application.Services;

public interface IAuthApplicationService
{
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);
    Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request);
    Task LogoutAsync(string refreshToken);
    Task<UserProfileDto> GetCurrentUserAsync();
    Task ChangePasswordAsync(ChangePasswordRequestDto request);
}

public class AuthApplicationService : IAuthApplicationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public AuthApplicationService(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
        {
            await _auditService.LogAsync("LoginFailed", "ApplicationUser", request.Email, isSuccess: false, errorMessage: "Invalid credentials or inactive account.");
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            await _auditService.LogAsync("LoginLockedOut", "ApplicationUser", user.Id.ToString(), isSuccess: false, errorMessage: "Account locked out.");
            throw new UnauthorizedException("Account is locked due to multiple failed login attempts. Try again later.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            await _auditService.LogAsync("LoginFailed", "ApplicationUser", user.Id.ToString(), isSuccess: false, errorMessage: "Wrong password.");
            throw new UnauthorizedException("Invalid email or password.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var (accessToken, refreshToken, expiresAt) = await _tokenService.GenerateTokensAsync(user);
        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        await _auditService.LogAsync("Login", "ApplicationUser", user.Id.ToString(), newValues: new { user.Email, Roles = roles });

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = expiresAt,
            User = MapUserProfile(user, roles)
        };
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
        var userIdStr = await _tokenService.ValidateRefreshTokenAsync(request.RefreshToken);
        if (!Guid.TryParse(userIdStr, out var userId))
            throw new UnauthorizedException("Invalid refresh token.");

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null || !user.IsActive)
            throw new UnauthorizedException("User account is inactive.");

        // Rotate: revoke old token and issue new pair
        await _tokenService.RevokeRefreshTokenAsync(request.RefreshToken, _currentUserService.IpAddress);
        var (accessToken, newRefreshToken, expiresAt) = await _tokenService.GenerateTokensAsync(user);
        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = expiresAt,
            User = MapUserProfile(user, roles)
        };
    }

    public async Task LogoutAsync(string refreshToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await _tokenService.RevokeRefreshTokenAsync(refreshToken, _currentUserService.IpAddress);
        }

        await _auditService.LogAsync("Logout", "ApplicationUser", _currentUserService.UserId);
    }

    public async Task<UserProfileDto> GetCurrentUserAsync()
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException();

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        return MapUserProfile(user, roles);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequestDto request)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException();

        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException(nameof(ApplicationUser), userId);

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToArray();
            throw new ValidationException(new Dictionary<string, string[]> { { "Password", errors } });
        }

        await _tokenService.RevokeAllUserTokensAsync(user.Id);
        await _auditService.LogAsync("ChangePassword", "ApplicationUser", user.Id.ToString());
    }

    private static UserProfileDto MapUserProfile(ApplicationUser user, List<string> roles) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        FullName = user.FullName,
        ProfileImageUrl = user.ProfileImageUrl,
        IsActive = user.IsActive,
        Roles = roles
    };
}
