
using GISManagement.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GISManagement.Api.Data;

public class GISDbContext : DbContext
{
    public GISDbContext(DbContextOptions<GISDbContext> options)
        : base(options)
    {
    }

    public DbSet<GISAsset> GISAssets => Set<GISAsset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GISAsset>(entity =>
        {
            entity.ToTable("GISAssets", "dbo");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.AssetName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(a => a.AssetType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(a => a.Description)
                .HasMaxLength(500);

            entity.Property(a => a.Status)
                .HasMaxLength(50)
                .IsRequired()
                .HasDefaultValue("Active");

            entity.Property(a => a.Location)
                .HasColumnType("geography");

            entity.Property(a => a.CreatedDate)
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(a => a.ModifiedDate)
                .HasColumnType("datetime2");
        });
    }
}
