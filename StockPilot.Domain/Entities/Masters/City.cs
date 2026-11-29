using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_City</summary>
public class City : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // FK
    public int StateId { get; set; }
    public State State { get; set; } = null!;
}
