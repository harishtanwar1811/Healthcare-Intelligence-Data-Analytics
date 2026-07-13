namespace SpecimenCheckIn.Api.Models;

public enum AuditAction { Receive, Flag, Close }

public class AuditEvent
{
    public int Id { get; set; }
    public int LabId { get; set; }
    public int ManifestId { get; set; }
    public int? SpecimenId { get; set; }
    public AuditAction Action { get; set; }
    public string ManifestCode { get; set; } = string.Empty;
    public string? SpecimenCode { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
