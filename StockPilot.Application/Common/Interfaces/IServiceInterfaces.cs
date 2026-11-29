using StockPilot.Domain.Entities.Identity;

namespace StockPilot.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    string? UserName { get; }
    string? Email { get; }
    IEnumerable<string> Roles { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
    string? IpAddress { get; }
}

public interface ITokenService
{
    Task<(string accessToken, string refreshToken, DateTime expiresAt)> GenerateTokensAsync(ApplicationUser user);
    Task<string> ValidateRefreshTokenAsync(string refreshToken);
    Task RevokeRefreshTokenAsync(string refreshToken, string? ipAddress = null);
    Task RevokeAllUserTokensAsync(Guid userId);
}

public interface IAuditService
{
    Task LogAsync(string action, string entityType, string? entityId = null,
                  object? oldValues = null, object? newValues = null,
                  bool isSuccess = true, string? errorMessage = null);
}

public interface IDocumentNumberService
{
    Task<string> GeneratePurchaseOrderNumberAsync();
    Task<string> GenerateGoodsReceiptNumberAsync();
    Task<string> GenerateSalesOrderNumberAsync();
    Task<string> GenerateTransferNumberAsync();
}
