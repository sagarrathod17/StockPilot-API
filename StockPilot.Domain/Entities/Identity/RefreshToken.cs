namespace StockPilot.Domain.Entities.Identity;

/// <summary>
/// Maps to SEC_RefreshToken
/// Short-lived JWT access token + long-lived refresh token rotation.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string Token { get; set; } = string.Empty;        // Hashed token stored in DB
    public string JwtId { get; set; } = string.Empty;        // Matches the JWT jti claim

    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedByIp { get; set; }

    public bool IsRevoked { get; set; } = false;
    public DateTime? RevokedAt { get; set; }
    public string? RevokedByIp { get; set; }
    public string? ReplacedByToken { get; set; }  // Token rotation chain

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsActive => !IsRevoked && !IsExpired;
}
