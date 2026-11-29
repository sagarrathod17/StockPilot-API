using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_Supplier</summary>
public class Supplier : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }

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

    public string? TaxNumber { get; set; }
    public bool IsActive { get; set; } = true;
}
