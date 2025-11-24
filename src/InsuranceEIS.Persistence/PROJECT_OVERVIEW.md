# InsuranceEIS.Persistence - Project Overview

## Purpose

**InsuranceEIS.Persistence** provides data access layer using Entity Framework Core with Repository Pattern.

## Responsibilities

- ✅ Entity Framework DbContext
- ✅ Database schema configuration
- ✅ Repository implementations
- ✅ NServiceBus saga persistence
- ✅ Seed data

## Project Structure

```
InsuranceEIS.Persistence/
├── ApplicationDbContext.cs
└── Repositories/
    ├── Repository.cs (generic)
    ├── FeedProcessingLogRepository.cs
    ├── MappingConfigurationRepository.cs
    └── EnrichmentCacheRepository.cs
```

## Core Components

### ApplicationDbContext

```csharp
public class ApplicationDbContext : DbContext
{
    public DbSet<FeedProcessingLog> FeedProcessingLogs { get; set; }
    public DbSet<ProcessingAudit> ProcessingAudits { get; set; }
    public DbSet<MappingConfiguration> MappingConfigurations { get; set; }
    public DbSet<EnrichmentCache> EnrichmentCaches { get; set; }
    public DbSet<IntegrationErrorLog> IntegrationErrorLogs { get; set; }
}
```

**Features:**
- Entity configuration (keys, indexes, relationships)
- Seed data for initial mappings
- Cascade delete rules
- Index optimization

### Repository<T>

Generic repository implementation:

```csharp
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly ApplicationDbContext _context;

    public virtual async Task<T?> GetByIdAsync(Guid id, ...)
    public virtual async Task<IEnumerable<T>> GetAllAsync(...)
    public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, ...)
    public virtual async Task<T> AddAsync(T entity, ...)
    public virtual async Task UpdateAsync(T entity, ...)
    public virtual async Task<int> SaveChangesAsync(...)
}
```

### Specialized Repositories

#### FeedProcessingLogRepository
```csharp
public async Task<FeedProcessingLog?> GetByFeedIdentifierAsync(string feedIdentifier, ...)
{
    return await _dbSet
        .Include(f => f.ProcessingAudits)  // Eager loading
        .FirstOrDefaultAsync(f => f.FeedIdentifier == feedIdentifier);
}
```

## Database Schema

**Indexes Created:**
- `FeedProcessingLogs.FeedIdentifier` (unique)
- `FeedProcessingLogs.Status`
- `FeedProcessingLogs.FeedType`
- `ProcessingAudits.FeedProcessingLogId`
- `MappingConfigurations.FeedType, IsActive`

## Seed Data

Initial mapping configurations:

```csharp
private void SeedData(ModelBuilder modelBuilder)
{
    var policyMappings = new[]
    {
        new MappingConfiguration
        {
            FeedType = FeedType.Policy,
            SourceField = "PolicyNumber",
            TargetField = "policyNumber",
            IsRequired = true,
            Order = 1
        },
        // ... more mappings
    };

    modelBuilder.Entity<MappingConfiguration>().HasData(policyMappings);
}
```

## Dependencies

- **InsuranceEIS.Domain** - Entities and interfaces
- **EF Core** (8.0) - ORM
- **EF Core SQL Server** - Provider
- **NServiceBus.Persistence.Sql** - Saga storage

---

**Target Framework**: net8.0
