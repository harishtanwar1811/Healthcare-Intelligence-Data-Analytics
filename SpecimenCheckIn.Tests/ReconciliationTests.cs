using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpecimenCheckIn.Api.Controllers;
using SpecimenCheckIn.Api.Data;
using SpecimenCheckIn.Api.DTOs;
using SpecimenCheckIn.Api.Models;
using SpecimenCheckIn.Api.Services;
using Xunit;

namespace SpecimenCheckIn.Tests;

public class ReconciliationTests
{
    private record Setup(AppDbContext Db, ManifestsController Controller, int ManifestId, List<int> SpecimenIds);

    private static Setup CreateSetup(string? dbName = null)
    {
        var db = BuildDb(1, dbName ?? Guid.NewGuid().ToString());

        var lab = new Lab { Name = "Test Lab" };
        db.Labs.Add(lab);
        db.SaveChanges();

        var manifest = new Manifest
        {
            LabId = lab.Id,
            Code = "MF-TEST-001",
            ClinicName = "Test Clinic",
            Bay = "Bay 1",
            Status = ManifestStatus.Open,
            SentAt = DateTime.UtcNow
        };
        db.Manifests.Add(manifest);
        db.SaveChanges();

        var specimens = new List<Specimen>
        {
            new() { ManifestId = manifest.Id, Code = "SP-001", Patient = "Alice", Site = "Arm", Provider = "Dr. A", Status = SpecimenStatus.Pending },
            new() { ManifestId = manifest.Id, Code = "SP-002", Patient = "Bob",   Site = "Leg", Provider = "Dr. A", Status = SpecimenStatus.Pending }
        };
        db.Specimens.AddRange(specimens);
        db.SaveChanges();

        return new Setup(db, new ManifestsController(db), manifest.Id, specimens.Select(s => s.Id).ToList());
    }

    private static AppDbContext BuildDb(int labId, string dbName) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options,
            new StaticTenantContext(labId));

    [Fact]
    public async Task CanClose_WhenAllSpecimensReceived()
    {
        var s = CreateSetup();
        foreach (var sid in s.SpecimenIds)
            await s.Controller.ReceiveSpecimen(s.ManifestId, sid);

        var result = await s.Controller.CloseManifest(s.ManifestId);

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<ManifestDetailDto>(ok.Value);
        Assert.Equal("Closed", dto.Status);
        Assert.Equal(0, dto.PendingCount);
    }

    [Fact]
    public async Task ClosedWithDiscrepancy_WhenFlaggedSpecimenExists()
    {
        var s = CreateSetup();
        await s.Controller.ReceiveSpecimen(s.ManifestId, s.SpecimenIds[0]);
        await s.Controller.FlagSpecimen(s.ManifestId, s.SpecimenIds[1]);

        var result = await s.Controller.CloseManifest(s.ManifestId);

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<ManifestDetailDto>(ok.Value);
        Assert.Equal("ClosedWithDiscrepancy", dto.Status);
    }

    [Fact]
    public async Task CannotClose_WhenPendingSpecimensRemain()
    {
        var s = CreateSetup();
        // Do not mark any specimen — leave them all Pending

        var result = await s.Controller.CloseManifest(s.ManifestId);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var error = Assert.IsType<ErrorResponse>(badRequest.Value);
        Assert.Equal("PENDING_SPECIMENS", error.Code);
    }

    [Fact]
    public async Task ReceiveTwice_IsIdempotent()
    {
        var s = CreateSetup();
        var sid = s.SpecimenIds[0];

        await s.Controller.ReceiveSpecimen(s.ManifestId, sid);
        var result = await s.Controller.ReceiveSpecimen(s.ManifestId, sid); // second call

        var ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<ManifestDetailDto>(ok.Value);
        Assert.Equal(1, dto.ReceivedCount); // still 1, not 2
        Assert.Equal(1, dto.PendingCount);
    }

    [Fact]
    public async Task FlagTwice_DoesNotCreateDuplicateDiscrepancy()
    {
        var s = CreateSetup();
        var sid = s.SpecimenIds[0];

        await s.Controller.FlagSpecimen(s.ManifestId, sid);
        await s.Controller.FlagSpecimen(s.ManifestId, sid); // second call

        var discrepancyCount = s.Db.Discrepancies.Count(d => d.SpecimenId == sid);
        Assert.Equal(1, discrepancyCount);
    }

    [Fact]
    public async Task CannotReceive_OnClosedManifest()
    {
        var s = CreateSetup();
        foreach (var sid in s.SpecimenIds)
            await s.Controller.ReceiveSpecimen(s.ManifestId, sid);
        await s.Controller.CloseManifest(s.ManifestId);

        var result = await s.Controller.ReceiveSpecimen(s.ManifestId, s.SpecimenIds[0]);

        Assert.IsType<BadRequestObjectResult>(result);
    }
}
