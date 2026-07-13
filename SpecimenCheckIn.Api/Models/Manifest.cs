namespace SpecimenCheckIn.Api.Models;

public class Manifest
{
    public int Id { get; set; }
    public int LabId { get; set; }
    public Lab Lab { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public string Bay { get; set; } = string.Empty;
    public ManifestStatus Status { get; set; } = ManifestStatus.Open;
    public DateTime SentAt { get; set; }
    public ICollection<Specimen> Specimens { get; set; } = new List<Specimen>();
    public ICollection<Discrepancy> Discrepancies { get; set; } = new List<Discrepancy>();
}

public enum ManifestStatus
{
    Open,
    Closed,
    ClosedWithDiscrepancy
}
