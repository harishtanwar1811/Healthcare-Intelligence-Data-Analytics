namespace SpecimenCheckIn.Api.Models;

public class Specimen
{
    public int Id { get; set; }
    public int ManifestId { get; set; }
    public Manifest Manifest { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string Patient { get; set; } = string.Empty;
    public string Site { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public SpecimenStatus Status { get; set; } = SpecimenStatus.Pending;
    public DateTime? ReceivedAt { get; set; }
    public string ReceivedBy { get; set; } = string.Empty;
}

public enum SpecimenStatus
{
    Pending,
    Received,
    Flagged
}
