using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_State</summary>
public class State : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // FK
    public int CountryId { get; set; }
    public Country Country { get; set; } = null!;

    // Navigation
    public ICollection<City> Cities { get; set; } = [];
}
