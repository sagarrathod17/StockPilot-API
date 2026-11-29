using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Audit;

/// <summary>
/// Maps to LOG_AuditLog — immutable. Never soft-deleted.
/// Records every important state change in the system.
/// </summary>
public class AuditLog
{
    public long Id { get; set; }   // Long to support high volume
    public string UserId { get; set; } = string.Empty;
    public string? UserName { get; set; }

    public string Action { get; set; } = string.Empty;      // e.g. "Create", "Update", "Delete", "Login"
    public string EntityType { get; set; } = string.Empty;  // e.g. "Product", "PurchaseOrder"
    public string? EntityId { get; set; }

    public string? OldValues { get; set; }  // JSON snapshot before change
    public string? NewValues { get; set; }  // JSON snapshot after change

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
}
