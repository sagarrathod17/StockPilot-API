using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Inventory;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_Warehouse</summary>
public class Warehouse : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;      // Unique short code e.g. WH-001
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    // Address
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? PostalCode { get; set; }
    public int? CityId { get; set; }
    public City? City { get; set; }
    public int? StateId { get; set; }
    public State? State { get; set; }
    public int? CountryId { get; set; }
    public Country? Country { get; set; }

    // Contact
    public string? Phone { get; set; }
    public string? Email { get; set; }

    // Manager (references ApplicationUser by Guid stored as string)
    public string? ManagerUserId { get; set; }

    // Navigation
    public ICollection<InventoryBalance> InventoryBalances { get; set; } = [];
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = [];
}
