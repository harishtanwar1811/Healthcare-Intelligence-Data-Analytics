namespace SpecimenCheckIn.Api.Models;

public class Discrepancy
{
    public int Id { get; set; }
    public int ManifestId { get; set; }
    public int SpecimenId { get; set; }
    public DiscrepancyType Type { get; set; }
    public DiscrepancyStatus Status { get; set; } = DiscrepancyStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum DiscrepancyType
{
    Missing,
    OffManifest
}

public enum DiscrepancyStatus
{
    Open,
    Resolved
}
