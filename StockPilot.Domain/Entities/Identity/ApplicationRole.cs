using Microsoft.AspNetCore.Identity;

namespace StockPilot.Domain.Entities.Identity;

/// <summary>
/// Maps to SEC_ApplicationRole
/// Extends ASP.NET Identity IdentityRole.
/// </summary>
public class ApplicationRole : IdentityRole<Guid>
{
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public ApplicationRole() : base() { }
    public ApplicationRole(string roleName) : base(roleName) { }
}
