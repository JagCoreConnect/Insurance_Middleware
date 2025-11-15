# Insurance EIS Integration - Quick Reference Guide

## 📖 What is This System?

A .NET 8 middleware that processes XML insurance feeds from a parent company and integrates them with an EIS (Enterprise Insurance Suite) system using NServiceBus saga orchestration.

---

## 🗂️ Documentation Index

| Document | Purpose |
|----------|---------|
| **[README.md](README.md)** | Getting started, setup, usage examples |
| **[SOLUTION_ARCHITECTURE.md](SOLUTION_ARCHITECTURE.md)** | Complete architecture overview |
| **[docs/EXTENSIBILITY_GUIDE.md](docs/EXTENSIBILITY_GUIDE.md)** | How to add new feed types |
| **[docs/ADDING_NEW_FEED_TYPE_EXAMPLE.md](docs/ADDING_NEW_FEED_TYPE_EXAMPLE.md)** | Step-by-step example |
| **[PROJECT_OVERVIEW.md](src/*/PROJECT_OVERVIEW.md)** | Each project's detailed docs |

---

## 🏗️ Solution Structure

```
InsuranceEISIntegration/
├── src/
│   ├── InsuranceEIS.Domain/           # 💎 Core entities (no dependencies)
│   ├── InsuranceEIS.Messages/         # 📨 NServiceBus contracts
│   ├── InsuranceEIS.Application/      # 🔧 Business logic & processors
│   ├── InsuranceEIS.Infrastructure/   # 🔌 External integrations
│   ├── InsuranceEIS.Persistence/      # 💾 Database access
│   ├── InsuranceEIS.Saga/            # ⚙️  NServiceBus orchestration
│   ├── InsuranceEIS.Mapping/         # 🗺️  Object mappings
│   └── InsuranceEIS.API/             # 🌐 REST API (entry point)
├── tests/                             # ✅ Unit & integration tests
├── database/                          # 📊 SQL migration scripts
└── docs/                              # 📚 Documentation
```

---

## 🔄 Processing Flow (5 Stages)

```
1. VALIDATE → 2. ENRICH → 3. MAP → 4. EXECUTE → 5. COMPLETE
    (60s)       (180s)      (60s)     (300s)
```

| Stage | What Happens | Timeout |
|-------|--------------|---------|
| **Validate** | Parse XML, validate required fields | 60s |
| **Enrich** | Call parent SDK for Policy/Customer/Coverage data | 180s |
| **Map** | Transform to EIS format using DB mappings | 60s |
| **Execute** | POST to EIS API | 300s |
| **Complete** | Update database, mark done | - |

---

## 🚀 Quick Start

### Run the Application

```bash
# 1. Setup database
cd database
sqlcmd -S (localdb)\mssqllocaldb -d InsuranceEIS -i 001_InitialSchema.sql

# 2. Run API
cd ../src/InsuranceEIS.API
dotnet run

# 3. Access Swagger
open https://localhost:5001/swagger
```

### Submit a Feed

```bash
curl -X POST https://localhost:5001/api/feed \
  -H "Content-Type: application/json" \
  -d '{
    "feedIdentifier": "TEST-001",
    "xmlContent": "<PolicyFeed><PolicyNumber>POL-123</PolicyNumber><EffectiveDate>2025-01-01</EffectiveDate></PolicyFeed>"
  }'
```

### Check Status

```bash
curl https://localhost:5001/api/feed/TEST-001
```

---

## 🧩 Key Projects

### InsuranceEIS.Domain
**Pure business domain** - entities, enums, models, interfaces.
- `FeedProcessingLog`, `ProcessingAudit`, `MappingConfiguration`
- `FeedType`, `ProcessingStatus`, `ErrorClassification`
- **No dependencies!**

### InsuranceEIS.Messages
**NServiceBus contracts** - commands, events, timeouts.
- Commands: `ValidateFeedCommand`, `EnrichFeedCommand`, etc.
- Events: `FeedReceivedEvent`, `ValidationCompletedEvent`, etc.
- Timeouts: `ProcessingTimeout`

### InsuranceEIS.Application
**Business logic** - services, processors, factory.
- `XmlParserService` - Parse and validate XML
- `DataEnrichmentService` - Orchestrate enrichment
- `MappingService` - Apply field mappings
- **`ProcessorFactory`** - Select processor by feed type (NEW!)
- **Processors**: Policy/Billing/Claims validators, generic enrichment/mapping/execution

### InsuranceEIS.Infrastructure
**External integrations** - Parent SDK wrapper, EIS client.
- `ParentCompanyService` - SDK wrapper with 60min caching
- `EISIntegrationService` - HTTP client to EIS
- `ResiliencePolicies` - Polly retry + circuit breaker

### InsuranceEIS.Persistence
**Data access** - EF Core, repositories.
- `ApplicationDbContext` - DbContext with all entities
- `Repository<T>` - Generic repository
- Specialized: `FeedProcessingLogRepository`, etc.

### InsuranceEIS.Saga
**Orchestration** - NServiceBus saga and handlers.
- `ProcessInsuranceFeedSaga` - Main orchestrator (generic!)
- **`GenericHandlers`** - Use ProcessorFactory (NEW!)
- Original handlers still available

### InsuranceEIS.API
**Entry point** - REST API, DI, hosting.
- `FeedController` - POST /api/feed, GET /api/feed/{id}
- `Program.cs` - DI registration, NServiceBus config
- Health checks, Swagger, Serilog

---

## 🎯 How to Add a New Feed Type

### Quick Steps (30 minutes)

**1. Add enum** (Domain/Enums/FeedType.cs)
```csharp
Commission = 8
```

**2. Create processor** (Application/Processors/)
```csharp
public class CommissionValidationProcessor : IValidationProcessor
{
    public async Task<ProcessorResult<Dictionary<string, object>>> ProcessAsync(...)
    {
        // Custom validation
    }

    public bool SupportsType(FeedType feedType) => feedType == FeedType.Commission;
}
```

**3. Register** (API/Program.cs)
```csharp
builder.Services.AddScoped<IValidationProcessor, CommissionValidationProcessor>();
```

**4. Configure** (appsettings.json + database)
```json
{
  "EISIntegration": {
    "Endpoints": {
      "Commission": "https://eis.example.com/api/commission"
    }
  }
}
```

```sql
INSERT INTO MappingConfigurations (FeedType, SourceField, TargetField, ...) VALUES (8, 'AgentId', 'agentId', ...);
```

**Done!** Saga automatically uses it.

---

## 📊 Database Tables

| Table | Purpose |
|-------|---------|
| `FeedProcessingLogs` | Track feed lifecycle |
| `ProcessingAudits` | Audit trail for each step |
| `MappingConfigurations` | Field mapping rules (database-driven!) |
| `EnrichmentCaches` | Cached SDK data (60min TTL) |
| `IntegrationErrorLogs` | Error tracking |
| Saga tables | NServiceBus-managed (auto-created) |

---

## 🔐 Configuration

### Connection Strings
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=InsuranceEIS;...",
    "AzureServiceBus": "Endpoint=sb://your-namespace.servicebus.windows.net/..."
  }
}
```

### Parent Company SDK
```json
{
  "ParentCompanySDK": {
    "ApiKey": "your-key",
    "BaseUrl": "https://api.parentcompany.com",
    "EnableCaching": true,
    "CacheDurationMinutes": 60
  }
}
```

### EIS Integration
```json
{
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy",
      "Claims": "https://eis.example.com/api/claims"
    },
    "ApiKey": "eis-key"
  }
}
```

---

## 🛡️ Error Handling

### Retry Policies

| Component | Policy | Config |
|-----------|--------|--------|
| **Parent SDK** | Retry with jitter | 3 attempts, exponential backoff |
| **EIS API** | Circuit breaker + Retry | 5 failures = 30s break, then 3 retries |
| **Saga** | Delayed retry | 3 retries, 10s increment |

### Error Classification

- **Transient** (Retry): Network errors, timeouts, 5xx errors
- **Permanent** (Fail): Validation errors, 4xx errors, business rules

---

## 📈 Monitoring

### Health Checks
```bash
curl https://localhost:5001/health
```

Checks:
- ✅ SQL Server connectivity
- ✅ Azure Service Bus connectivity
- ✅ Parent Company SDK availability
- ✅ EIS API availability

### Logging (Serilog)

Logs to:
- Console (development)
- File: `logs/insuranceeis-{date}.txt`
- Application Insights (production)

### Key Metrics

- Feed processing rate
- Success/failure ratio
- Processing time per stage
- Retry counts
- Cache hit rate

---

## 🧪 Testing

### Run Tests
```bash
# Unit tests
cd tests/InsuranceEIS.UnitTests
dotnet test

# Integration tests
cd tests/InsuranceEIS.IntegrationTests
dotnet test
```

### Test Coverage

- ✅ XML Parser
- ✅ Data Enrichment
- ✅ Mapping Service
- ✅ Saga orchestration
- ✅ Processors
- ✅ API endpoints

---

## 🏷️ Supported Feed Types

| Feed Type | Description | Status |
|-----------|-------------|--------|
| **Policy** | Policy creation/update | ✅ Implemented |
| **Billing** | Billing transactions | ✅ Implemented |
| **Claims** | Claims processing | ✅ Implemented |
| **Payment** | Payment processing | ✅ Implemented |
| **Endorsement** | Policy endorsements | ✅ Implemented |
| **Cancellation** | Policy cancellations | ✅ Implemented |
| **Renewal** | Policy renewals | ✅ Implemented |
| **Custom** | Add new types easily! | 🔧 Extensible |

---

## 💡 Common Tasks

### Add a New Transformation Rule

1. Add to `MappingService.ApplyTransform()`:
```csharp
"customrule" => YourTransformLogic(value)
```

2. Use in database:
```sql
UPDATE MappingConfigurations
SET TransformRule = 'customrule'
WHERE SourceField = 'YourField';
```

### Change Timeout for a Stage

Update `appsettings.json`:
```json
{
  "SagaTimeouts": {
    "Enrichment": 300  // Increase to 5 minutes
  }
}
```

### Add a New EIS Endpoint

1. Add to `appsettings.json`:
```json
{
  "EISIntegration": {
    "Endpoints": {
      "NewModule": "https://eis.example.com/api/newmodule"
    }
  }
}
```

2. Update `EISIntegrationService.GetEndpointForFeedType()`:
```csharp
FeedType.NewType => _settings.Endpoints["NewModule"]
```

---

## 🐛 Troubleshooting

### Feed Stuck in "Received"
- Check Azure Service Bus for messages
- Check application logs for errors
- Verify NServiceBus endpoint is running

### Enrichment Failing
- Check Parent Company SDK health: `/health`
- Verify API key in configuration
- Check cache for stale data

### EIS Integration Failing
- Check EIS API health: `/health`
- Verify endpoint URLs
- Check circuit breaker state (logs)
- Review `IntegrationErrorLogs` table

### Database Connection Issues
- Verify connection string
- Check SQL Server is running
- Ensure database exists

---

## 📞 Support

- **Documentation**: Start with `/docs` folder
- **Architecture**: See `SOLUTION_ARCHITECTURE.md`
- **Extensibility**: See `docs/EXTENSIBILITY_GUIDE.md`
- **Examples**: See `docs/ADDING_NEW_FEED_TYPE_EXAMPLE.md`
- **Project Details**: See `PROJECT_OVERVIEW.md` in each project

---

## 🎓 Learning Path

**New to the codebase?**

1. ✅ Read `README.md` - Setup and run
2. ✅ Read this `QUICK_REFERENCE.md` - Overview
3. ✅ Read `SOLUTION_ARCHITECTURE.md` - Deep dive
4. ✅ Review `InsuranceEIS.Domain/PROJECT_OVERVIEW.md` - Core concepts
5. ✅ Review `InsuranceEIS.Saga/PROJECT_OVERVIEW.md` - Orchestration
6. ✅ Review `docs/EXTENSIBILITY_GUIDE.md` - How to extend
7. ✅ Try adding a new feed type using the example

---

## 📝 Cheat Sheet

### File a Feed Manually (for testing)

```bash
curl -X POST https://localhost:5001/api/feed \
  -H "Content-Type: application/json" \
  -d @sample-feed.json
```

### Query Feed Status

```sql
SELECT FeedIdentifier, FeedType, Status, ReceivedAt, CompletedAt, RetryCount
FROM FeedProcessingLogs
WHERE FeedIdentifier = 'TEST-001';
```

### View Processing Audit Trail

```sql
SELECT Step, IsSuccess, DurationMs, Timestamp, ErrorMessage
FROM ProcessingAudits
WHERE FeedProcessingLogId = 'guid-here'
ORDER BY Timestamp;
```

### Check Saga State

```sql
SELECT *
FROM [NServiceBus_Saga_Table]  -- Name varies
WHERE CorrelationProperty = 'feed-identifier';
```

---

**Version**: 1.0
**Last Updated**: 2025-11-15
**Maintained By**: Development Team
