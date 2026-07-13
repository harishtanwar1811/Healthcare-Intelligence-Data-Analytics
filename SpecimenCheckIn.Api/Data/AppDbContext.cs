using Microsoft.EntityFrameworkCore;
using SpecimenCheckIn.Api.Models;
using SpecimenCheckIn.Api.Services;

namespace SpecimenCheckIn.Api.Data;

public class AppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Lab> Labs => Set<Lab>();
    public DbSet<Manifest> Manifests => Set<Manifest>();
    public DbSet<Specimen> Specimens => Set<Specimen>();
    public DbSet<Discrepancy> Discrepancies => Set<Discrepancy>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // LabId == 0 is the design-time / seeding bypass — never returned by a real request
        modelBuilder.Entity<Manifest>()
            .HasQueryFilter(m => _tenantContext.LabId == 0 || m.LabId == _tenantContext.LabId);

        modelBuilder.Entity<AuditEvent>()
            .HasQueryFilter(a => _tenantContext.LabId == 0 || a.LabId == _tenantContext.LabId);

        modelBuilder.Entity<Manifest>()
            .Property(m => m.Status).HasConversion<string>();

        modelBuilder.Entity<Specimen>()
            .Property(s => s.Status).HasConversion<string>();

        modelBuilder.Entity<Discrepancy>()
            .Property(d => d.Type).HasConversion<string>();

        modelBuilder.Entity<Discrepancy>()
            .Property(d => d.Status).HasConversion<string>();

        modelBuilder.Entity<AuditEvent>()
            .Property(a => a.Action).HasConversion<string>();

        modelBuilder.Entity<AuditEvent>()
            .HasIndex(a => new { a.LabId, a.ManifestId });

        modelBuilder.Entity<Manifest>()
            .HasMany(m => m.Specimens)
            .WithOne(s => s.Manifest)
            .HasForeignKey(s => s.ManifestId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Manifest>()
            .HasMany(m => m.Discrepancies)
            .WithOne()
            .HasForeignKey(d => d.ManifestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
