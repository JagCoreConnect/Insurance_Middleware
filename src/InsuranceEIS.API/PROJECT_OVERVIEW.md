# InsuranceEIS.API - Project Overview

## Purpose

**InsuranceEIS.API** is the **main entry point** - a .NET 8 Web API that hosts the application, configures dependency injection, and provides REST endpoints.

## Responsibilities

- ✅ REST API endpoints (FeedController)
- ✅ Dependency Injection configuration
- ✅ NServiceBus endpoint configuration
- ✅ Health checks
- ✅ Swagger/OpenAPI documentation
- ✅ Serilog logging configuration
- ✅ Application hosting

## Project Structure

```
InsuranceEIS.API/
├── Controllers/
│   └── FeedController.cs
├── HealthChecks/
│   ├── ParentCompanyHealthCheck.cs
│   └── EISHealthCheck.cs
├── Models/
│   └── SubmitFeedRequest.cs
├── Program.cs (MAIN)
└── appsettings.json
```

## Core Components

### FeedController

REST API for feed submission and status checking:

```csharp
[ApiController]
[Route("api/[controller]")]
public class FeedController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> SubmitFeed([FromBody] SubmitFeedRequest request)
    {
        // 1. Identify feed type from XML
        var feedType = _xmlParser.IdentifyFeedType(request.XmlContent);

        // 2. Create FeedProcessingLog
        var feedLog = new FeedProcessingLog
        {
            FeedIdentifier = request.FeedIdentifier ?? Guid.NewGuid().ToString(),
            FeedType = feedType,
            Status = ProcessingStatus.Received,
            RawXmlContent = request.XmlContent
        };
        await _feedRepository.AddAsync(feedLog);

        // 3. Publish FeedReceivedEvent (starts saga)
        await _messageSession.Publish(new FeedReceivedEvent { ... });

        return Accepted(new { feedIdentifier, feedType, status = "Processing" });
    }

    [HttpGet("{feedIdentifier}")]
    public async Task<IActionResult> GetFeedStatus(string feedIdentifier)
    {
        var feed = await _feedRepository.GetByFeedIdentifierAsync(feedIdentifier);
        return Ok(new { feed.Status, feed.ReceivedAt, feed.CompletedAt });
    }
}
```

### Program.cs

**Main application configuration:**

```csharp
var builder = WebApplication.CreateBuilder(args);

// Serilog Configuration
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.File("logs/insuranceeis-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<IFeedProcessingLogRepository, FeedProcessingLogRepository>();

// Services
builder.Services.AddScoped<IXmlParserService, XmlParserService>();
builder.Services.AddScoped<IDataEnrichmentService, DataEnrichmentService>();
builder.Services.AddScoped<IParentCompanyService, ParentCompanyService>();
builder.Services.AddScoped<IEISIntegrationService, EISIntegrationService>();

// Generic Processor Factory (NEW!)
builder.Services.AddSingleton<IProcessorFactory, ProcessorFactory>();

// Register Processors (Strategy Pattern)
builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, ClaimsValidationProcessor>();
builder.Services.AddScoped<IEnrichmentProcessor, GenericEnrichmentProcessor>();
builder.Services.AddScoped<IMappingProcessor, GenericMappingProcessor>();
builder.Services.AddScoped<IExecutionProcessor, GenericExecutionProcessor>();

// HTTP Clients with Polly
builder.Services.AddHttpClient("EISClient", client => { ... })
    .AddPolicyHandler(ResiliencePolicies.GetCombinedPolicy(...));

// Mapster
builder.Services.AddMappingServices();

// Health Checks
builder.Services.AddHealthChecks()
    .AddSqlServer(...)
    .AddCheck<ParentCompanyHealthCheck>("ParentCompany")
    .AddCheck<EISHealthCheck>("EIS");

// NServiceBus
builder.Host.UseNServiceBus(context =>
{
    var endpointConfiguration = new EndpointConfiguration("InsuranceEIS");

    // Azure Service Bus Transport
    var transport = endpointConfiguration.UseTransport<AzureServiceBusTransport>();
    transport.ConnectionString(...);

    // SQL Persistence for Sagas
    var persistence = endpointConfiguration.UsePersistence<SqlPersistence>();
    persistence.SqlDialect<SqlDialect.MsSqlServer>();

    // Retry Policy
    var recoverability = endpointConfiguration.Recoverability();
    recoverability.Delayed(delayed =>
    {
        delayed.NumberOfRetries(3);
        delayed.TimeIncrease(TimeSpan.FromSeconds(10));
    });

    return endpointConfiguration;
});

var app = builder.Build();

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
```

## API Endpoints

### POST /api/feed
Submit a new insurance feed for processing.

**Request:**
```json
{
  "feedIdentifier": "FEED-001",  // Optional
  "xmlContent": "<PolicyFeed>...</PolicyFeed>"
}
```

**Response:**
```json
{
  "feedIdentifier": "FEED-001",
  "feedType": "Policy",
  "status": "Processing",
  "feedProcessingLogId": "guid"
}
```

### GET /api/feed/{feedIdentifier}
Get processing status of a feed.

**Response:**
```json
{
  "feedIdentifier": "FEED-001",
  "feedType": "Policy",
  "status": "Completed",
  "receivedAt": "2025-11-15T10:00:00Z",
  "completedAt": "2025-11-15T10:00:05Z",
  "retryCount": 0,
  "errorDetails": null
}
```

### GET /health
System health check.

**Response:**
```json
{
  "status": "Healthy",
  "checks": {
    "SqlServer": "Healthy",
    "ParentCompany": "Healthy",
    "EIS": "Healthy"
  }
}
```

### GET /swagger
Swagger UI for API documentation.

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=InsuranceEIS;...",
    "AzureServiceBus": "Endpoint=sb://...servicebus.windows.net/..."
  },
  "ParentCompanySDK": {
    "ApiKey": "your-api-key",
    "BaseUrl": "https://api.parentcompany.com",
    "EnableCaching": true,
    "CacheDurationMinutes": 60
  },
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy"
    }
  },
  "SagaTimeouts": {
    "Validation": 60,
    "Enrichment": 180,
    "Mapping": 60,
    "Execution": 300
  }
}
```

## Health Checks

Custom health check implementations:

```csharp
public class ParentCompanyHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, ...)
    {
        var isHealthy = await _parentCompanyService.HealthCheckAsync();
        return isHealthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Parent Company SDK unavailable");
    }
}
```

## Logging

Serilog with multiple sinks:

- **Console**: Development visibility
- **File**: Daily rolling logs
- **Application Insights**: Production monitoring

```csharp
_logger.LogInformation("Feed {FeedIdentifier} submitted", feedIdentifier);
_logger.LogError(ex, "Error processing feed {FeedIdentifier}", feedIdentifier);
```

## Dependencies

- **All other projects** (Domain, Messages, Application, Infrastructure, Persistence, Saga, Mapping)
- **NServiceBus.Transport.AzureServiceBus**
- **Serilog.AspNetCore**
- **Swashbuckle.AspNetCore**
- **AspNetCore.HealthChecks.***

## Running the Application

```bash
cd src/InsuranceEIS.API
dotnet run
```

Access:
- API: `https://localhost:5001`
- Swagger: `https://localhost:5001/swagger`
- Health: `https://localhost:5001/health`

---

**Project Type**: Web API (.NET 8)
**Target Framework**: net8.0
