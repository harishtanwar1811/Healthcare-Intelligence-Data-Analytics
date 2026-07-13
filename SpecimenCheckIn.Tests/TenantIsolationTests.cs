using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpecimenCheckIn.Api.Controllers;
using SpecimenCheckIn.Api.Data;
using SpecimenCheckIn.Api.DTOs;
using SpecimenCheckIn.Api.Models;
using SpecimenCheckIn.Api.Services;
using Xunit;

namespace SpecimenCheckIn.Tests;

public class TenantIsolationTests
{
    private record SeedResult(int Lab1Id, int Lab2Id, int Manifest1Id, int Manifest2Id, int Specimen1Id, int Specimen2Id, string DbName);

    private static AppDbContext BuildDb(int labId, string dbName) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options,
            new StaticTenantContext(labId));

    private static SeedResult SeedCrossTenantData()
    {
        var dbName = Guid.NewGuid().ToString();

        // LabId=0 bypasses the global query filter — used only for seeding
        using var seedDb = BuildDb(0, dbName);

        var lab1 = new Lab { Name = "Riverside Lab" };
        var lab2 = new Lab { Name = "Northgate Derm" };
        seedDb.Labs.AddRange(lab1, lab2);
        seedDb.SaveChanges();

        var m1 = new Manifest { LabId = lab1.Id, Code = "MF-LAB1", ClinicName = "Clinic 1", Bay = "Bay 1", Status = ManifestStatus.Open, SentAt = DateTime.UtcNow };
        var m2 = new Manifest { LabId = lab2.Id, Code = "MF-LAB2", ClinicName = "Clinic 2", Bay = "Bay 1", Status = ManifestStatus.Open, SentAt = DateTime.UtcNow };
        seedDb.Manifests.AddRange(m1, m2);
        seedDb.SaveChanges();

        var s1 = new Specimen { ManifestId = m1.Id, Code = "SP-LAB1", Patient = "Alice", Site = "Arm", Provider = "Dr. A", Status = SpecimenStatus.Pending };
        var s2 = new Specimen { ManifestId = m2.Id, Code = "SP-LAB2", Patient = "Bob",   Site = "Arm", Provider = "Dr. B", Status = SpecimenStatus.Pending };
        seedDb.Specimens.AddRange(s1, s2);
        seedDb.SaveChanges();

        return new SeedResult(lab1.Id, lab2.Id, m1.Id, m2.Id, s1.Id, s2.Id, dbName);
    }

    [Fact]
    public async Task ListManifests_ReturnsOnly_CurrentTenantManifests()
    {
        var seed = SeedCrossTenantData();
        var controller = new ManifestsController(BuildDb(seed.Lab1Id, seed.DbName));

        var result = await controller.ListManifests();

        var ok = Assert.IsType<OkObjectResult>(result);
        var manifests = Assert.IsAssignableFrom<IEnumerable<ManifestSummaryDto>>(ok.Value).ToList();
        Assert.Single(manifests);
        Assert.Equal("MF-LAB1", manifests[0].Code);
    }

    [Fact]
    public async Task GetManifest_Returns404_ForOtherTenantManifest()
    {
        var seed = SeedCrossTenantData();
        var controller = new ManifestsController(BuildDb(seed.Lab1Id, seed.DbName));

        // Lab 1 trying to fetch Lab 2's manifest
        var result = await controller.GetManifest(seed.Manifest2Id);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task ReceiveSpecimen_Returns404_ForOtherTenantManifest()
    {
        var seed = SeedCrossTenantData();
        var controller = new ManifestsController(BuildDb(seed.Lab1Id, seed.DbName));

        // Lab 1 trying to receive a specimen that belongs to Lab 2's manifest
        var result = await controller.ReceiveSpecimen(seed.Manifest2Id, seed.Specimen2Id);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task CloseManifest_Returns404_ForOtherTenantManifest()
    {
        var seed = SeedCrossTenantData();
        // Mark Lab2's specimen received using Lab2's context first
        using var db2 = BuildDb(seed.Lab2Id, seed.DbName);
        var ctrl2 = new ManifestsController(db2);
        await ctrl2.ReceiveSpecimen(seed.Manifest2Id, seed.Specimen2Id);

        // Now Lab 1 tries to close Lab 2's manifest
        var controller1 = new ManifestsController(BuildDb(seed.Lab1Id, seed.DbName));
        var result = await controller1.CloseManifest(seed.Manifest2Id);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}
