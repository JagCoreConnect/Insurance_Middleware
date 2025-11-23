// =============================================================================
// InsuranceEISDbContext - Entity Framework Core DbContext
// =============================================================================
// Main database context for the Insurance EIS Integration System.
// Includes entities for feed processing, batch processing, and rejections.
// =============================================================================

using InsuranceEIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InsuranceEIS.Infrastructure.Persistence;

/// <summary>
/// Main database context for Insurance EIS
/// </summary>
public class InsuranceEISDbContext : DbContext
{
    public InsuranceEISDbContext(DbContextOptions<InsuranceEISDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Feed processing logs
    /// </summary>
    public DbSet<FeedProcessingLog> FeedProcessingLogs => Set<FeedProcessingLog>();

    /// <summary>
    /// Processing audit records
    /// </summary>
    public DbSet<ProcessingAudit> ProcessingAudits => Set<ProcessingAudit>();

    /// <summary>
    /// Mapping configurations
    /// </summary>
    public DbSet<MappingConfiguration> MappingConfigurations => Set<MappingConfiguration>();

    /// <summary>
    /// Enrichment cache
    /// </summary>
    public DbSet<EnrichmentCache> EnrichmentCache => Set<EnrichmentCache>();

    /// <summary>
    /// Integration error logs
    /// </summary>
    public DbSet<IntegrationErrorLog> IntegrationErrorLogs => Set<IntegrationErrorLog>();

    /// <summary>
    /// Batch processing logs
    /// </summary>
    public DbSet<BatchProcessingLog> BatchProcessingLogs => Set<BatchProcessingLog>();

    /// <summary>
    /// Billing item processing logs
    /// </summary>
    public DbSet<BillingItemProcessingLog> BillingItemProcessingLogs => Set<BillingItemProcessingLog>();

    /// <summary>
    /// Billing item rejections
    /// </summary>
    public DbSet<BillingItemRejection> BillingItemRejections => Set<BillingItemRejection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // FeedProcessingLog configuration
        modelBuilder.Entity<FeedProcessingLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.FeedIdentifier).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ReceivedAt);

            entity.Property(e => e.FeedIdentifier).IsRequired().HasMaxLength(100);
            entity.Property(e => e.RawXmlContent).HasColumnType("nvarchar(max)");
            entity.Property(e => e.EnrichedData).HasColumnType("nvarchar(max)");
            entity.Property(e => e.MappedData).HasColumnType("nvarchar(max)");
            entity.Property(e => e.EISResponse).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ErrorDetails).HasMaxLength(4000);
        });

        // ProcessingAudit configuration
        modelBuilder.Entity<ProcessingAudit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.FeedProcessingLogId);

            entity.HasOne<FeedProcessingLog>()
                .WithMany(f => f.ProcessingAudits)
                .HasForeignKey(a => a.FeedProcessingLogId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // BatchProcessingLog configuration
        modelBuilder.Entity<BatchProcessingLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.BatchId).IsUnique();
            entity.HasIndex(e => e.CorrelationId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.ReceivedAt);

            entity.Property(e => e.CorrelationId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SourceUrl).HasMaxLength(2000);
            entity.Property(e => e.ContainerName).HasMaxLength(100);
            entity.Property(e => e.BlobPath).HasMaxLength(1000);
            entity.Property(e => e.ErrorMessage).HasMaxLength(4000);
            entity.Property(e => e.WarningsJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ArchiveUrl).HasMaxLength(2000);
            entity.Property(e => e.SourceSystem).HasMaxLength(100);
            entity.Property(e => e.EventGridEventId).HasMaxLength(100);
        });

        // BillingItemProcessingLog configuration
        modelBuilder.Entity<BillingItemProcessingLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.BatchId);
            entity.HasIndex(e => e.ItemId);
            entity.HasIndex(e => new { e.BatchId, e.Status });

            entity.Property(e => e.CorrelationId).HasMaxLength(100);
            entity.Property(e => e.ItemIdentifier).HasMaxLength(200);
            entity.Property(e => e.Organization).HasMaxLength(100);
            entity.Property(e => e.ProductLine).HasMaxLength(100);
            entity.Property(e => e.TransactionType).HasMaxLength(50);
            entity.Property(e => e.ItemDataJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ResultDataJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ErrorMessage).HasMaxLength(4000);

            entity.HasOne(e => e.BatchLog)
                .WithMany(b => b.ItemLogs)
                .HasForeignKey(e => e.BatchId)
                .HasPrincipalKey(b => b.BatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // BillingItemRejection configuration
        modelBuilder.Entity<BillingItemRejection>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.BatchId);
            entity.HasIndex(e => e.ItemId);
            entity.HasIndex(e => e.CorrelationId);
            entity.HasIndex(e => e.Organization);
            entity.HasIndex(e => e.IsReviewed);
            entity.HasIndex(e => e.ResolutionStatus);
            entity.HasIndex(e => e.RejectedAt);

            entity.Property(e => e.CorrelationId).HasMaxLength(100);
            entity.Property(e => e.ItemIdentifier).HasMaxLength(200);
            entity.Property(e => e.Organization).HasMaxLength(100);
            entity.Property(e => e.ProductLine).HasMaxLength(100);
            entity.Property(e => e.TransactionType).HasMaxLength(50);
            entity.Property(e => e.ItemDataJson).IsRequired().HasColumnType("nvarchar(max)");
            entity.Property(e => e.ValidationErrorsJson).IsRequired().HasColumnType("nvarchar(max)");
            entity.Property(e => e.ReviewedBy).HasMaxLength(100);
            entity.Property(e => e.ReviewNotes).HasMaxLength(2000);
            entity.Property(e => e.ResolutionNotes).HasMaxLength(2000);

            entity.HasOne(e => e.BatchLog)
                .WithMany(b => b.Rejections)
                .HasForeignKey(e => e.BatchId)
                .HasPrincipalKey(b => b.BatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MappingConfiguration configuration
        modelBuilder.Entity<MappingConfiguration>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.FeedType, e.SourceField }).IsUnique();
        });

        // EnrichmentCache configuration
        modelBuilder.Entity<EnrichmentCache>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CacheKey).IsUnique();
            entity.HasIndex(e => e.ExpiresAt);
        });

        // IntegrationErrorLog configuration
        modelBuilder.Entity<IntegrationErrorLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.FeedProcessingLogId);
            entity.HasIndex(e => e.OccurredAt);
        });
    }
}
