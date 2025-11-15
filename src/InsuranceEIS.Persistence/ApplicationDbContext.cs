using InsuranceEIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InsuranceEIS.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<FeedProcessingLog> FeedProcessingLogs { get; set; }
    public DbSet<ProcessingAudit> ProcessingAudits { get; set; }
    public DbSet<MappingConfiguration> MappingConfigurations { get; set; }
    public DbSet<EnrichmentCache> EnrichmentCaches { get; set; }
    public DbSet<IntegrationErrorLog> IntegrationErrorLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<FeedProcessingLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.FeedIdentifier).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.FeedType);
            entity.HasIndex(e => e.SagaId);

            entity.Property(e => e.FeedIdentifier)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.ErrorDetails)
                .HasMaxLength(4000);

            entity.HasMany(e => e.ProcessingAudits)
                .WithOne(e => e.FeedProcessingLog)
                .HasForeignKey(e => e.FeedProcessingLogId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProcessingAudit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.FeedProcessingLogId);
            entity.HasIndex(e => e.SagaId);
            entity.HasIndex(e => e.Timestamp);

            entity.Property(e => e.Step)
                .IsRequired()
                .HasMaxLength(100);
        });

        modelBuilder.Entity<MappingConfiguration>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.FeedType, e.IsActive });
            entity.HasIndex(e => e.SourceField);

            entity.Property(e => e.SourceField)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.TargetField)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.TransformRule)
                .HasMaxLength(500);
        });

        modelBuilder.Entity<EnrichmentCache>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Key).IsUnique();
            entity.HasIndex(e => e.ExpiresAt);

            entity.Property(e => e.Key)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Source)
                .HasMaxLength(100);
        });

        modelBuilder.Entity<IntegrationErrorLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Service);
            entity.HasIndex(e => e.Classification);
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.CorrelationId);

            entity.Property(e => e.Service)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.ErrorMessage)
                .IsRequired()
                .HasMaxLength(2000);
        });

        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        var policyMappings = new[]
        {
            new MappingConfiguration
            {
                Id = Guid.NewGuid(),
                FeedType = Domain.Enums.FeedType.Policy,
                SourceField = "PolicyNumber",
                TargetField = "policyNumber",
                IsRequired = true,
                Order = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new MappingConfiguration
            {
                Id = Guid.NewGuid(),
                FeedType = Domain.Enums.FeedType.Policy,
                SourceField = "PolicyDetails.PolicyHolderName",
                TargetField = "policyHolderName",
                IsRequired = true,
                Order = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new MappingConfiguration
            {
                Id = Guid.NewGuid(),
                FeedType = Domain.Enums.FeedType.Policy,
                SourceField = "PolicyDetails.EffectiveDate",
                TargetField = "effectiveDate",
                TransformRule = "dateformat",
                IsRequired = true,
                Order = 3,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        modelBuilder.Entity<MappingConfiguration>().HasData(policyMappings);
    }
}
