using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_Country</summary>
public class Country : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty; // ISO alpha-2 e.g. IN, US
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<State> States { get; set; } = [];
}
