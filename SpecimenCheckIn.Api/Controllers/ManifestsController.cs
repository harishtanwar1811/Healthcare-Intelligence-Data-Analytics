using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpecimenCheckIn.Api.Data;
using SpecimenCheckIn.Api.DTOs;
using SpecimenCheckIn.Api.Models;

namespace SpecimenCheckIn.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ManifestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ManifestsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> ListManifests()
    {
        var manifests = await _db.Manifests
            .Include(m => m.Specimens)
            .OrderByDescending(m => m.SentAt)
            .ToListAsync();

        return Ok(manifests.Select(ToSummaryDto));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetManifest(int id)
    {
        var manifest = await _db.Manifests
            .Include(m => m.Specimens)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (manifest is null)
            return NotFound(new ErrorResponse("Manifest not found.", "MANIFEST_NOT_FOUND"));

        return Ok(ToDetailDto(manifest));
    }

    [HttpPost("{id:int}/specimens/{sid:int}/receive")]
    public async Task<IActionResult> ReceiveSpecimen(int id, int sid)
    {
        var manifest = await _db.Manifests
            .Include(m => m.Specimens)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (manifest is null)
            return NotFound(new ErrorResponse("Manifest not found.", "MANIFEST_NOT_FOUND"));

        if (manifest.Status != ManifestStatus.Open)
            return BadRequest(new ErrorResponse("Manifest is already closed.", "MANIFEST_CLOSED"));

        var specimen = manifest.Specimens.FirstOrDefault(s => s.Id == sid);
        if (specimen is null)
            return NotFound(new ErrorResponse("Specimen not found on this manifest.", "SPECIMEN_NOT_FOUND"));

        if (specimen.Status == SpecimenStatus.Received)
            return Ok(ToDetailDto(manifest)); // idempotent — already received, no audit entry

        specimen.Status = SpecimenStatus.Received;
        specimen.ReceivedAt = DateTime.UtcNow;
        specimen.ReceivedBy = "Lab Tech 1"; // stubbed — would come from JWT claim in production
        WriteAudit(manifest, AuditAction.Receive, specimen);
        await _db.SaveChangesAsync();

        return Ok(ToDetailDto(manifest));
    }

    [HttpPost("{id:int}/specimens/{sid:int}/flag")]
    public async Task<IActionResult> FlagSpecimen(int id, int sid)
    {
        var manifest = await _db.Manifests
            .Include(m => m.Specimens)
            .Include(m => m.Discrepancies)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (manifest is null)
            return NotFound(new ErrorResponse("Manifest not found.", "MANIFEST_NOT_FOUND"));

        if (manifest.Status != ManifestStatus.Open)
            return BadRequest(new ErrorResponse("Manifest is already closed.", "MANIFEST_CLOSED"));

        var specimen = manifest.Specimens.FirstOrDefault(s => s.Id == sid);
        if (specimen is null)
            return NotFound(new ErrorResponse("Specimen not found on this manifest.", "SPECIMEN_NOT_FOUND"));

        bool stateChanged = specimen.Status != SpecimenStatus.Flagged;
        specimen.Status = SpecimenStatus.Flagged;

        // Idempotent: only one discrepancy per specimen
        if (!manifest.Discrepancies.Any(d => d.SpecimenId == sid))
        {
            _db.Discrepancies.Add(new Discrepancy
            {
                ManifestId = id,
                SpecimenId = sid,
                Type = DiscrepancyType.Missing,
                Status = DiscrepancyStatus.Open,
                CreatedAt = DateTime.UtcNow
            });
        }

        if (stateChanged)
            WriteAudit(manifest, AuditAction.Flag, specimen);

        await _db.SaveChangesAsync();

        // Reload specimens for fresh counts
        await _db.Entry(manifest).Collection(m => m.Specimens).LoadAsync();
        return Ok(ToDetailDto(manifest));
    }

    [HttpPost("{id:int}/close")]
    public async Task<IActionResult> CloseManifest(int id)
    {
        var manifest = await _db.Manifests
            .Include(m => m.Specimens)
            .Include(m => m.Discrepancies)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (manifest is null)
            return NotFound(new ErrorResponse("Manifest not found.", "MANIFEST_NOT_FOUND"));

        if (manifest.Status != ManifestStatus.Open)
            return BadRequest(new ErrorResponse("Manifest is already closed.", "MANIFEST_CLOSED"));

        var pendingCount = manifest.Specimens.Count(s => s.Status == SpecimenStatus.Pending);
        if (pendingCount > 0)
            return BadRequest(new ErrorResponse(
                $"Cannot close: {pendingCount} specimen(s) still pending. Mark each received or flag as missing first.",
                "PENDING_SPECIMENS"));

        var hasOpenDiscrepancies = manifest.Discrepancies.Any(d => d.Status == DiscrepancyStatus.Open);
        manifest.Status = hasOpenDiscrepancies
            ? ManifestStatus.ClosedWithDiscrepancy
            : ManifestStatus.Closed;

        WriteAudit(manifest, AuditAction.Close);
        await _db.SaveChangesAsync();
        return Ok(ToDetailDto(manifest));
    }

    [HttpGet("{id:int}/audit")]
    public async Task<IActionResult> GetAuditLog(int id)
    {
        var manifest = await _db.Manifests.FirstOrDefaultAsync(m => m.Id == id);
        if (manifest is null)
            return NotFound(new ErrorResponse("Manifest not found.", "MANIFEST_NOT_FOUND"));

        var events = await _db.AuditEvents
            .Where(a => a.ManifestId == id)
            .OrderByDescending(a => a.OccurredAt)
            .Select(a => new AuditEventDto(
                a.Id, a.Action.ToString(), a.ManifestCode,
                a.SpecimenCode, a.PerformedBy, a.OccurredAt))
            .ToListAsync();

        return Ok(events);
    }

    private void WriteAudit(Manifest manifest, AuditAction action, Specimen? specimen = null)
    {
        _db.AuditEvents.Add(new AuditEvent
        {
            LabId = manifest.LabId,
            ManifestId = manifest.Id,
            SpecimenId = specimen?.Id,
            Action = action,
            ManifestCode = manifest.Code,
            SpecimenCode = specimen?.Code,
            PerformedBy = "Lab Tech 1",
            OccurredAt = DateTime.UtcNow
        });
    }

    private static ManifestSummaryDto ToSummaryDto(Manifest m) => new(
        m.Id, m.Code, m.ClinicName, m.Bay, m.Status.ToString(), m.SentAt,
        m.Specimens.Count,
        m.Specimens.Count(s => s.Status == SpecimenStatus.Received),
        m.Specimens.Count(s => s.Status == SpecimenStatus.Pending),
        m.Specimens.Count(s => s.Status == SpecimenStatus.Flagged)
    );

    private static ManifestDetailDto ToDetailDto(Manifest m) => new(
        m.Id, m.Code, m.ClinicName, m.Bay, m.Status.ToString(), m.SentAt,
        m.Specimens.Count,
        m.Specimens.Count(s => s.Status == SpecimenStatus.Received),
        m.Specimens.Count(s => s.Status == SpecimenStatus.Pending),
        m.Specimens.Count(s => s.Status == SpecimenStatus.Flagged),
        m.Specimens
            .OrderBy(s => s.Code)
            .Select(s => new SpecimenDto(
                s.Id, s.Code, s.Patient, s.Site, s.Provider,
                s.Status.ToString(), s.ReceivedAt, s.ReceivedBy))
            .ToList()
    );
}
