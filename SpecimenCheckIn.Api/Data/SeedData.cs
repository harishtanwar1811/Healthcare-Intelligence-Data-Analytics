using SpecimenCheckIn.Api.Models;

namespace SpecimenCheckIn.Api.Data;

public static class SeedData
{
    public static void Initialize(AppDbContext db)
    {
        if (db.Labs.Any()) return;

        var lab1 = new Lab { Name = "Riverside Lab" };
        var lab2 = new Lab { Name = "Northgate Derm" };
        db.Labs.AddRange(lab1, lab2);
        db.SaveChanges();

        var sentBase = new DateTime(2026, 5, 26, 10, 48, 0, DateTimeKind.Utc);

        // Manifest 1 — Lab 1, Open, 7 specimens: 6 Received, 1 Pending
        var mf42 = new Manifest
        {
            LabId = lab1.Id,
            Code = "MF-2026-0042",
            ClinicName = "Riverside Clinic",
            Bay = "Bay 2",
            Status = ManifestStatus.Open,
            SentAt = sentBase
        };
        db.Manifests.Add(mf42);
        db.SaveChanges();

        var received = DateTime.UtcNow.AddHours(-1);
        var mf42Specimens = new[]
        {
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0041", Patient = "Sarah Lin",   Site = "Right cheek",   Provider = "Dr. Patel", Status = SpecimenStatus.Received, ReceivedAt = received, ReceivedBy = "Lab Tech 1" },
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0042", Patient = "Sarah Lin",   Site = "Left cheek",    Provider = "Dr. Patel", Status = SpecimenStatus.Received, ReceivedAt = received, ReceivedBy = "Lab Tech 1" },
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0043", Patient = "Marcus Reed", Site = "Back, upper",   Provider = "Dr. Chen",  Status = SpecimenStatus.Received, ReceivedAt = received, ReceivedBy = "Lab Tech 1" },
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0044", Patient = "Marcus Reed", Site = "Right shoulder",Provider = "Dr. Chen",  Status = SpecimenStatus.Received, ReceivedAt = received, ReceivedBy = "Lab Tech 1" },
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0045", Patient = "Priya Shah",  Site = "Scalp",         Provider = "Dr. Reed",  Status = SpecimenStatus.Received, ReceivedAt = received, ReceivedBy = "Lab Tech 1" },
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0046", Patient = "Tom Alvarez", Site = "Left forearm",  Provider = "Dr. Patel", Status = SpecimenStatus.Received, ReceivedAt = received, ReceivedBy = "Lab Tech 1" },
            new Specimen { ManifestId = mf42.Id, Code = "SP-2026-A0047", Patient = "Jane Doe",    Site = "Left forearm",  Provider = "Dr. Patel", Status = SpecimenStatus.Pending }
        };
        db.Specimens.AddRange(mf42Specimens);

        db.SaveChanges();

        // Seed audit events for the 6 already-received specimens on mf42
        foreach (var s in mf42Specimens.Where(s => s.Status == SpecimenStatus.Received))
        {
            db.AuditEvents.Add(new AuditEvent
            {
                LabId = lab1.Id, ManifestId = mf42.Id, SpecimenId = s.Id,
                Action = AuditAction.Receive, ManifestCode = mf42.Code,
                SpecimenCode = s.Code, PerformedBy = "Lab Tech 1",
                OccurredAt = received
            });
        }

        // Manifest 2 — Lab 1, Closed, all received
        var mf40 = new Manifest
        {
            LabId = lab1.Id,
            Code = "MF-2026-0040",
            ClinicName = "Riverside Clinic",
            Bay = "Bay 2",
            Status = ManifestStatus.Closed,
            SentAt = sentBase.AddDays(-2)
        };
        db.Manifests.Add(mf40);
        db.SaveChanges();

        var mf40Specimens = new List<Specimen>();
        for (int i = 1; i <= 18; i++)
        {
            var s = new Specimen
            {
                ManifestId = mf40.Id,
                Code = $"SP-2026-B{i:D4}",
                Patient = $"Patient {i}",
                Site = "Various",
                Provider = "Dr. Patel",
                Status = SpecimenStatus.Received,
                ReceivedAt = received.AddDays(-2),
                ReceivedBy = "Lab Tech 1"
            };
            mf40Specimens.Add(s);
            db.Specimens.Add(s);
        }
        db.SaveChanges();

        foreach (var s in mf40Specimens)
        {
            db.AuditEvents.Add(new AuditEvent
            {
                LabId = lab1.Id, ManifestId = mf40.Id, SpecimenId = s.Id,
                Action = AuditAction.Receive, ManifestCode = mf40.Code,
                SpecimenCode = s.Code, PerformedBy = "Lab Tech 1",
                OccurredAt = received.AddDays(-2)
            });
        }
        db.AuditEvents.Add(new AuditEvent
        {
            LabId = lab1.Id, ManifestId = mf40.Id,
            Action = AuditAction.Close, ManifestCode = mf40.Code,
            PerformedBy = "Lab Tech 1",
            OccurredAt = received.AddDays(-2).AddMinutes(15)
        });

        // Manifest 3 — Lab 2, Open, 8 specimens: 7 Received, 1 Flagged with discrepancy
        var mf39 = new Manifest
        {
            LabId = lab2.Id,
            Code = "MF-2026-0039",
            ClinicName = "Northgate Derm",
            Bay = "Bay 1",
            Status = ManifestStatus.Open,
            SentAt = sentBase.AddDays(-3)
        };
        db.Manifests.Add(mf39);
        db.SaveChanges();

        var mf39Specimens = new List<Specimen>();
        for (int i = 1; i <= 7; i++)
        {
            var s = new Specimen
            {
                ManifestId = mf39.Id,
                Code = $"SP-2026-C{i:D4}",
                Patient = $"Patient {i}",
                Site = "Various",
                Provider = "Dr. Moore",
                Status = SpecimenStatus.Received,
                ReceivedAt = received.AddDays(-3),
                ReceivedBy = "Lab Tech 2"
            };
            mf39Specimens.Add(s);
            db.Specimens.Add(s);
        }

        var flaggedSpecimen = new Specimen
        {
            ManifestId = mf39.Id,
            Code = "SP-2026-C0008",
            Patient = "Patient 8",
            Site = "Left arm",
            Provider = "Dr. Moore",
            Status = SpecimenStatus.Flagged
        };
        db.Specimens.Add(flaggedSpecimen);
        db.SaveChanges();

        foreach (var s in mf39Specimens)
        {
            db.AuditEvents.Add(new AuditEvent
            {
                LabId = lab2.Id, ManifestId = mf39.Id, SpecimenId = s.Id,
                Action = AuditAction.Receive, ManifestCode = mf39.Code,
                SpecimenCode = s.Code, PerformedBy = "Lab Tech 2",
                OccurredAt = received.AddDays(-3)
            });
        }
        db.AuditEvents.Add(new AuditEvent
        {
            LabId = lab2.Id, ManifestId = mf39.Id, SpecimenId = flaggedSpecimen.Id,
            Action = AuditAction.Flag, ManifestCode = mf39.Code,
            SpecimenCode = flaggedSpecimen.Code, PerformedBy = "Lab Tech 2",
            OccurredAt = received.AddDays(-3).AddMinutes(5)
        });

        db.Discrepancies.Add(new Discrepancy
        {
            ManifestId = mf39.Id,
            SpecimenId = flaggedSpecimen.Id,
            Type = DiscrepancyType.Missing,
            Status = DiscrepancyStatus.Open,
            CreatedAt = DateTime.UtcNow
        });

        db.SaveChanges();
    }
}
