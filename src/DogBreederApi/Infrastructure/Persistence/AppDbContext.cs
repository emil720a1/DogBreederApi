using DogBreederApi.Domain.Entities;
using DogBreederApi.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DogBreederApi.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Litter> Litters => Set<Litter>();
    public DbSet<BreederBenefit> BreederBenefits => Set<BreederBenefit>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Litter>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(l => l.BreederId);
        });

        modelBuilder.Entity<BreederBenefit>(entity =>
        {
            entity.HasKey(b => b.BreederId);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Action).HasMaxLength(256);
            entity.HasIndex(a => a.EntityId);
        });

        // Seed data
        modelBuilder.Entity<BreederBenefit>().HasData(new
        {
            BreederId = SeedDataConstants.TestBreederId,
            FreeLimit = 3,
            UsedCount = 0
        });

        modelBuilder.Entity<Litter>().HasData(new
        {
            Id = SeedDataConstants.TestLitterId,
            BreederId = SeedDataConstants.TestBreederId,
            Status = LitterStatus.Approved,
            CreatedAt = new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc)
        });
    }
}
