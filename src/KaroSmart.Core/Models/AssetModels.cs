namespace KaroSmart.Core.Models;

public sealed class FixedAsset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AssetTag { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public DateOnly AcquisitionDate { get; set; }
    public decimal Cost { get; set; }
    public int UsefulLifeYears { get; set; } = 5;
    public decimal SalvageValue { get; set; }
    public string Location { get; set; } = "";
    public string Status { get; set; } = "InService"; // InService, UnderMaintenance, Disposed

    public decimal AnnualDepreciation =>
        UsefulLifeYears <= 0 ? 0m : Math.Round((Cost - SalvageValue) / UsefulLifeYears, 2, MidpointRounding.AwayFromZero);
}
