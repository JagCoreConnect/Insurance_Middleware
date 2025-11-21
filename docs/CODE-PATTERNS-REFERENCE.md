# Code Patterns & Implementation Reference

**Purpose:** Quick reference for key code patterns and implementations in the system
**Audience:** Developers, Architects
**Updated:** 2025-01-21

---

## Table of Contents

1. [NServiceBus Saga Pattern](#nservicebus-saga-pattern)
2. [Strategy + Factory Pattern](#strategy--factory-pattern)
3. [Repository Pattern](#repository-pattern)
4. [Resilience Patterns (Polly)](#resilience-patterns-polly)
5. [Authentication & Security](#authentication--security)
6. [Message Definitions](#message-definitions)
7. [Configuration Patterns](#configuration-patterns)
8. [Testing Patterns](#testing-patterns)

---

## NServiceBus Saga Pattern

### Complete Saga Implementation

**File:** `src/InsuranceEIS.Saga/FeedProcessingSaga.cs`

```csharp
public class FeedProcessingSaga : Saga<FeedProcessingSagaData>,
    IAmStartedByMessages<StartFeedProcessing>,
    IHandleMessages<FeedValidated>,
    IHandleMessages<FeedEnriched>,
    IHandleMessages<FeedMapped>,
    IHandleMessages<FeedExecuted>,
    IHandleTimeouts<FeedProcessingTimeout>
{
    private readonly ILogger<FeedProcessingSaga> _logger;
    private readonly IFeedProcessingLogRepository _feedLogRepo;

    // =========================================================================
    // SAGA MAPPING: How NServiceBus finds the saga instance
    // =========================================================================
    protected override void ConfigureHowToFindSaga(
        SagaPropertyMapper<FeedProcessingSagaData> mapper)
    {
        // Map saga state property to message property
        mapper.MapSaga(saga => saga.FeedId)
            .ToMessage<StartFeedProcessing>(msg => msg.FeedId)
            .ToMessage<FeedValidated>(msg => msg.FeedId)
            .ToMessage<FeedEnriched>(msg => msg.FeedId)
            .ToMessage<FeedMapped>(msg => msg.FeedId)
            .ToMessage<FeedExecuted>(msg => msg.FeedId);
    }

    // =========================================================================
    // STAGE 1: START SAGA
    // =========================================================================
    public async Task Handle(StartFeedProcessing message, IMessageHandlerContext context)
    {
        _logger.LogInformation(
            "Starting feed processing saga for FeedId: {FeedId}, FeedType: {FeedType}",
            message.FeedId, message.FeedType);

        // Initialize saga state
        Data.FeedId = message.FeedId;
        Data.FeedType = message.FeedType;
        Data.XmlContent = message.XmlContent;
        Data.CurrentStage = ProcessingStage.Validation;
        Data.StartedAt = DateTime.UtcNow;

        // Request timeout for overall saga processing
        await RequestTimeout<FeedProcessingTimeout>(
            context,
            TimeSpan.FromMinutes(15));

        // Send validation command
        await context.Send(new ValidateFeed
        {
            FeedId = message.FeedId,
            FeedType = message.FeedType,
            XmlContent = message.XmlContent
        });

        // Request timeout for validation stage
        await RequestTimeout<ValidationStageTimeout>(
            context,
            TimeSpan.FromSeconds(60));
    }

    // =========================================================================
    // STAGE 2: VALIDATION COMPLETED
    // =========================================================================
    public async Task Handle(FeedValidated message, IMessageHandlerContext context)
    {
        if (!message.IsValid)
        {
            _logger.LogWarning(
                "Feed validation failed for FeedId: {FeedId}, Errors: {Errors}",
                Data.FeedId, string.Join("; ", message.ValidationErrors));

            Data.CurrentStage = ProcessingStage.Failed;
            Data.CompletedAt = DateTime.UtcNow;

            await _feedLogRepo.UpdateStatusAsync(Data.FeedId, "Failed", message.ValidationErrors);

            // Publish failure event
            await context.Publish(new FeedProcessingFailed
            {
                FeedId = Data.FeedId,
                Reason = "Validation failed",
                Errors = message.ValidationErrors
            });

            // Complete saga
            MarkAsComplete();
            return;
        }

        _logger.LogInformation("Feed validation successful for FeedId: {FeedId}", Data.FeedId);

        Data.ValidationCompleted = true;
        Data.CurrentStage = ProcessingStage.Enrichment;

        // Send enrichment command
        await context.Send(new EnrichFeed
        {
            FeedId = Data.FeedId,
            FeedType = Data.FeedType,
            ValidatedData = message.ValidatedData
        });

        // Request timeout for enrichment stage
        await RequestTimeout<EnrichmentStageTimeout>(
            context,
            TimeSpan.FromMinutes(3));
    }

    // =========================================================================
    // STAGE 3: ENRICHMENT COMPLETED
    // =========================================================================
    public async Task Handle(FeedEnriched message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Feed enrichment successful for FeedId: {FeedId}", Data.FeedId);

        Data.EnrichmentCompleted = true;
        Data.CurrentStage = ProcessingStage.Mapping;

        await context.Send(new MapFeed
        {
            FeedId = Data.FeedId,
            FeedType = Data.FeedType,
            EnrichedData = message.EnrichedData
        });

        await RequestTimeout<MappingStageTimeout>(
            context,
            TimeSpan.FromSeconds(60));
    }

    // =========================================================================
    // STAGE 4: MAPPING COMPLETED
    // =========================================================================
    public async Task Handle(FeedMapped message, IMessageHandlerContext context)
    {
        _logger.LogInformation("Feed mapping successful for FeedId: {FeedId}", Data.FeedId);

        Data.MappingCompleted = true;
        Data.CurrentStage = ProcessingStage.Execution;

        await context.Send(new ExecuteFeed
        {
            FeedId = Data.FeedId,
            FeedType = Data.FeedType,
            MappedData = message.MappedData
        });

        await RequestTimeout<ExecutionStageTimeout>(
            context,
            TimeSpan.FromMinutes(5));
    }

    // =========================================================================
    // STAGE 5: EXECUTION COMPLETED
    // =========================================================================
    public async Task Handle(FeedExecuted message, IMessageHandlerContext context)
    {
        _logger.LogInformation(
            "Feed execution successful for FeedId: {FeedId}, EISResponse: {Response}",
            Data.FeedId, message.EISResponse);

        Data.ExecutionCompleted = true;
        Data.CurrentStage = ProcessingStage.Completed;
        Data.CompletedAt = DateTime.UtcNow;

        var duration = Data.CompletedAt.Value - Data.StartedAt;

        await _feedLogRepo.UpdateStatusAsync(
            Data.FeedId,
            "Completed",
            $"Processing completed in {duration.TotalSeconds:F2}s");

        // Publish completion event
        await context.Publish(new FeedProcessingCompleted
        {
            FeedId = Data.FeedId,
            FeedType = Data.FeedType,
            Duration = duration,
            CompletedAt = Data.CompletedAt.Value
        });

        // Complete saga (removes from persistence)
        MarkAsComplete();
    }

    // =========================================================================
    // TIMEOUT HANDLING
    // =========================================================================
    public async Task Timeout(FeedProcessingTimeout state, IMessageHandlerContext context)
    {
        _logger.LogError(
            "Feed processing timeout for FeedId: {FeedId} at stage: {Stage}",
            Data.FeedId, Data.CurrentStage);

        Data.CurrentStage = ProcessingStage.Failed;
        Data.CompletedAt = DateTime.UtcNow;

        await _feedLogRepo.UpdateStatusAsync(
            Data.FeedId,
            "Failed",
            $"Timeout at stage: {Data.CurrentStage}");

        await context.Publish(new FeedProcessingFailed
        {
            FeedId = Data.FeedId,
            Reason = $"Timeout at stage: {Data.CurrentStage}"
        });

        MarkAsComplete();
    }
}
```

### Saga State (Data)

```csharp
public class FeedProcessingSagaData : ContainSagaData
{
    // Required by NServiceBus
    public Guid Id { get; set; }
    public string Originator { get; set; }
    public string OriginalMessageId { get; set; }

    // Business data
    public Guid FeedId { get; set; } // Correlation property
    public FeedType FeedType { get; set; }
    public string XmlContent { get; set; }

    // Stage tracking
    public ProcessingStage CurrentStage { get; set; }
    public bool ValidationCompleted { get; set; }
    public bool EnrichmentCompleted { get; set; }
    public bool MappingCompleted { get; set; }
    public bool ExecutionCompleted { get; set; }

    // Timing
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
```

---

## Strategy + Factory Pattern

### Strategy Interface

```csharp
// File: src/InsuranceEIS.Application/Interfaces/Processors/IValidationProcessor.cs
public interface IValidationProcessor
{
    /// <summary>
    /// Determines if this processor supports the given feed type
    /// </summary>
    bool SupportsType(FeedType feedType);

    /// <summary>
    /// Validates the feed content according to business rules
    /// </summary>
    Task<ValidationResult> ValidateAsync(string xmlContent);
}
```

### Concrete Strategy

```csharp
// File: src/InsuranceEIS.Application/Processors/PolicyValidationProcessor.cs
public class PolicyValidationProcessor : IValidationProcessor
{
    private readonly ILogger<PolicyValidationProcessor> _logger;

    public bool SupportsType(FeedType feedType)
    {
        return feedType == FeedType.Policy;
    }

    public async Task<ValidationResult> ValidateAsync(string xmlContent)
    {
        _logger.LogInformation("Validating Policy feed");

        var errors = new List<string>();

        // Parse XML
        var policyFeed = XDocument.Parse(xmlContent);

        // Business Rule 1: Policy number format
        var policyNumber = policyFeed.Root?.Element("PolicyNumber")?.Value;
        if (string.IsNullOrEmpty(policyNumber) || !Regex.IsMatch(policyNumber, @"^POL-\d{4}-\d{6}$"))
        {
            errors.Add("Policy number must match format: POL-YYYY-NNNNNN");
        }

        // Business Rule 2: Effective date < Expiration date
        var effectiveDate = DateTime.Parse(policyFeed.Root?.Element("EffectiveDate")?.Value ?? "");
        var expirationDate = DateTime.Parse(policyFeed.Root?.Element("ExpirationDate")?.Value ?? "");

        if (effectiveDate >= expirationDate)
        {
            errors.Add("Effective date must be before expiration date");
        }

        // Business Rule 3: At least one coverage
        var coverages = policyFeed.Root?.Element("Coverages")?.Elements("Coverage");
        if (coverages == null || !coverages.Any())
        {
            errors.Add("At least one coverage is required");
        }

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }
}
```

### Factory Implementation

```csharp
// File: src/InsuranceEIS.Application/Factories/ProcessorFactory.cs
public class ProcessorFactory : IProcessorFactory
{
    private readonly IEnumerable<IValidationProcessor> _validationProcessors;
    private readonly IEnumerable<IEnrichmentProcessor> _enrichmentProcessors;
    private readonly IEnumerable<IMappingProcessor> _mappingProcessors;
    private readonly IEnumerable<IExecutionProcessor> _executionProcessors;

    // All processors injected via DI
    public ProcessorFactory(
        IEnumerable<IValidationProcessor> validationProcessors,
        IEnumerable<IEnrichmentProcessor> enrichmentProcessors,
        IEnumerable<IMappingProcessor> mappingProcessors,
        IEnumerable<IExecutionProcessor> executionProcessors)
    {
        _validationProcessors = validationProcessors;
        _enrichmentProcessors = enrichmentProcessors;
        _mappingProcessors = mappingProcessors;
        _executionProcessors = executionProcessors;
    }

    public IValidationProcessor GetValidationProcessor(FeedType feedType)
    {
        // Find processor that supports this feed type
        var processor = _validationProcessors
            .FirstOrDefault(p => p.SupportsType(feedType));

        if (processor == null)
        {
            throw new InvalidOperationException(
                $"No validation processor found for feed type: {feedType}");
        }

        return processor;
    }

    // Similar methods for other processor types...
}
```

### DI Registration (Program.cs)

```csharp
// Register factory
builder.Services.AddSingleton<IProcessorFactory, ProcessorFactory>();

// Register all validation processors (automatically discovered by factory)
builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, ClaimsValidationProcessor>();
```

---

## Repository Pattern

### Repository Interface

```csharp
// File: src/InsuranceEIS.Domain/Interfaces/IFeedProcessingLogRepository.cs
public interface IFeedProcessingLogRepository
{
    Task<FeedProcessingLog> GetByIdAsync(Guid feedId);
    Task<List<FeedProcessingLog>> GetByStatusAsync(string status);
    Task CreateAsync(FeedProcessingLog log);
    Task UpdateStatusAsync(Guid feedId, string status, string message);
    Task<bool> ExistsAsync(Guid feedId);
}
```

### Repository Implementation

```csharp
// File: src/InsuranceEIS.Persistence/Repositories/FeedProcessingLogRepository.cs
public class FeedProcessingLogRepository : IFeedProcessingLogRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<FeedProcessingLogRepository> _logger;

    public FeedProcessingLogRepository(
        ApplicationDbContext context,
        ILogger<FeedProcessingLogRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<FeedProcessingLog> GetByIdAsync(Guid feedId)
    {
        return await _context.FeedProcessingLogs
            .FirstOrDefaultAsync(f => f.FeedId == feedId);
    }

    public async Task<List<FeedProcessingLog>> GetByStatusAsync(string status)
    {
        return await _context.FeedProcessingLogs
            .Where(f => f.Status == status)
            .OrderByDescending(f => f.ReceivedAt)
            .ToListAsync();
    }

    public async Task CreateAsync(FeedProcessingLog log)
    {
        _context.FeedProcessingLogs.Add(log);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Created feed processing log for FeedId: {FeedId}",
            log.FeedId);
    }

    public async Task UpdateStatusAsync(Guid feedId, string status, string message)
    {
        var log = await GetByIdAsync(feedId);
        if (log == null)
        {
            _logger.LogWarning(
                "Attempted to update non-existent feed log: {FeedId}",
                feedId);
            return;
        }

        log.Status = status;
        log.LastModifiedAt = DateTime.UtcNow;

        if (status == "Completed")
        {
            log.CompletedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Updated feed status: FeedId={FeedId}, Status={Status}",
            feedId, status);
    }

    public async Task<bool> ExistsAsync(Guid feedId)
    {
        return await _context.FeedProcessingLogs
            .AnyAsync(f => f.FeedId == feedId);
    }
}
```

### DI Registration

```csharp
// Program.cs
builder.Services.AddScoped<IFeedProcessingLogRepository, FeedProcessingLogRepository>();
```

---

## Resilience Patterns (Polly)

### Combined Policy (Retry + Circuit Breaker)

```csharp
// File: src/InsuranceEIS.Infrastructure/Resilience/ResiliencePolicies.cs
public static class ResiliencePolicies
{
    public static IAsyncPolicy<HttpResponseMessage> GetCombinedPolicy(ILogger logger)
    {
        // Retry policy with exponential backoff and jitter
        var retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .Or<TimeoutException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt =>
                {
                    // Exponential backoff: 2s, 4s, 8s
                    var exponentialBackoff = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));

                    // Add jitter (randomness) to prevent thundering herd
                    var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1000));

                    return exponentialBackoff + jitter;
                },
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    logger.LogWarning(
                        "Retry {RetryCount} after {Delay}ms. Reason: {Reason}",
                        retryCount,
                        timespan.TotalMilliseconds,
                        outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                });

        // Circuit breaker policy
        var circuitBreakerPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .Or<TimeoutException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,  // Open after 5 failures
                durationOfBreak: TimeSpan.FromSeconds(30), // Stay open for 30s
                onBreak: (outcome, duration) =>
                {
                    logger.LogError(
                        "Circuit breaker opened for {Duration}s. Reason: {Reason}",
                        duration.TotalSeconds,
                        outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                },
                onReset: () =>
                {
                    logger.LogInformation("Circuit breaker reset");
                },
                onHalfOpen: () =>
                {
                    logger.LogInformation("Circuit breaker half-open, testing...");
                });

        // Wrap policies: outer (circuit breaker) wraps inner (retry)
        // Flow: Request → Circuit Breaker → Retry → HTTP Call
        return Policy.WrapAsync(circuitBreakerPolicy, retryPolicy);
    }
}
```

### HttpClient Configuration with Polly

```csharp
// Program.cs
builder.Services.AddHttpClient("EISClient", client =>
{
    var eisSettings = builder.Configuration.GetSection("EISIntegration").Get<EISSettings>();
    if (eisSettings?.Endpoints.TryGetValue("Billing", out var baseUrl) == true)
    {
        client.BaseAddress = new Uri(baseUrl);
    }
    client.Timeout = TimeSpan.FromSeconds(60);
})
.AddPolicyHandler((services, request) =>
    ResiliencePolicies.GetCombinedPolicy(
        services.GetRequiredService<ILogger<Program>>()));
```

### Using HttpClient in Service

```csharp
// File: src/InsuranceEIS.Application/Services/EISIntegrationService.cs
public class EISIntegrationService : IEISIntegrationService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public async Task<EISResponse> SendToBillingAsync(BillingData data)
    {
        // Get client with pre-configured Polly policies
        var httpClient = _httpClientFactory.CreateClient("EISClient");

        // This single call automatically has:
        // - 3 retries with exponential backoff
        // - Circuit breaker protection
        // - 60-second timeout
        var response = await httpClient.PostAsJsonAsync("/api/billing", data);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EISResponse>();
    }
}
```

---

## Authentication & Security

### API Key Authentication Handler

```csharp
// File: src/InsuranceEIS.API/Authentication/ApiKeyAuthenticationHandler.cs
public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private readonly ApiKeySettings _apiKeySettings;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // 1. Check if API key header exists
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var apiKeyHeaderValues))
        {
            return AuthenticateResult.Fail($"Missing {Options.HeaderName} header");
        }

        var providedApiKey = apiKeyHeaderValues.FirstOrDefault();

        // 2. Validate API key against configuration
        var apiKeyDef = _apiKeySettings.ValidApiKeys
            .FirstOrDefault(k => k.Key == providedApiKey && k.IsActive);

        if (apiKeyDef == null)
        {
            _logger.LogWarning(
                "Invalid API key attempted from {RemoteIp}",
                Request.HttpContext.Connection.RemoteIpAddress);
            return AuthenticateResult.Fail("Invalid API key");
        }

        // 3. Check expiration
        if (apiKeyDef.ExpiresAt.HasValue && apiKeyDef.ExpiresAt.Value < DateTime.UtcNow)
        {
            return AuthenticateResult.Fail("API key has expired");
        }

        // 4. Create authenticated principal with claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, apiKeyDef.ClientName),
            new Claim("ApiKeyId", apiKeyDef.ClientName),
            new Claim(ClaimTypes.NameIdentifier, apiKeyDef.ClientName)
        };

        // Add role claims
        foreach (var role in apiKeyDef.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        _logger.LogInformation(
            "Successful API key authentication for client {ClientName}",
            apiKeyDef.ClientName);

        return AuthenticateResult.Success(ticket);
    }
}
```

### FluentValidation with XXE Prevention

```csharp
// File: src/InsuranceEIS.API/Validators/SubmitFeedRequestValidator.cs
public class SubmitFeedRequestValidator : AbstractValidator<SubmitFeedRequest>
{
    private const int MaxXmlContentLength = 10 * 1024 * 1024; // 10 MB

    public SubmitFeedRequestValidator()
    {
        RuleFor(x => x.XmlContent)
            .NotEmpty().WithMessage("XML content is required")
            .MaximumLength(MaxXmlContentLength).WithMessage("XML content exceeds maximum size of 10 MB")
            .Must(BeValidXml).WithMessage("XML content is not well-formed")
            .Must(NotContainDangerousXmlPatterns).WithMessage("XML contains potentially dangerous patterns");

        RuleFor(x => x.FeedType)
            .IsInEnum().WithMessage("Invalid feed type");

        RuleFor(x => x.FeedIdentifier)
            .MaximumLength(200)
            .Matches(@"^[a-zA-Z0-9\-_]+$").WithMessage("Feed identifier must be alphanumeric");
    }

    private bool BeValidXml(string xmlContent)
    {
        try
        {
            XDocument.Parse(xmlContent);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool NotContainDangerousXmlPatterns(string xmlContent)
    {
        // XXE prevention: Block dangerous XML patterns
        var dangerousPatterns = new[]
        {
            "<!DOCTYPE",   // DOCTYPE declaration (XXE risk)
            "<!ENTITY",    // Entity declaration (XXE risk)
            "SYSTEM",      // System entity (file access)
            "PUBLIC"       // Public entity (external resource)
        };

        return !dangerousPatterns.Any(pattern =>
            xmlContent.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }
}
```

---

## Message Definitions

### Commands (Direct recipient, tell someone to do something)

```csharp
// File: src/InsuranceEIS.Messages/Commands/StartFeedProcessing.cs
public class StartFeedProcessing : ICommand
{
    public Guid FeedId { get; set; }
    public FeedType FeedType { get; set; }
    public string XmlContent { get; set; }
    public string FeedIdentifier { get; set; }
}

// File: src/InsuranceEIS.Messages/Commands/ValidateFeed.cs
public class ValidateFeed : ICommand
{
    public Guid FeedId { get; set; }
    public FeedType FeedType { get; set; }
    public string XmlContent { get; set; }
}
```

### Events (Broadcast, something happened)

```csharp
// File: src/InsuranceEIS.Messages/Events/FeedValidated.cs
public class FeedValidated : IEvent
{
    public Guid FeedId { get; set; }
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; }
    public string ValidatedData { get; set; }
}

// File: src/InsuranceEIS.Messages/Events/FeedProcessingCompleted.cs
public class FeedProcessingCompleted : IEvent
{
    public Guid FeedId { get; set; }
    public FeedType FeedType { get; set; }
    public TimeSpan Duration { get; set; }
    public DateTime CompletedAt { get; set; }
}
```

### Sending Commands

```csharp
// In saga or handler
await context.Send(new ValidateFeed
{
    FeedId = Data.FeedId,
    FeedType = Data.FeedType,
    XmlContent = Data.XmlContent
});
```

### Publishing Events

```csharp
// In saga or handler
await context.Publish(new FeedProcessingCompleted
{
    FeedId = Data.FeedId,
    FeedType = Data.FeedType,
    Duration = duration,
    CompletedAt = DateTime.UtcNow
});
```

---

## Configuration Patterns

### Strongly-Typed Configuration

```csharp
// Configuration class
public class EISSettings
{
    public Dictionary<string, string> Endpoints { get; set; } = new();
    public string ApiKey { get; set; }
    public int Timeout { get; set; }
    public int MaxRetries { get; set; }
}

// Registration in Program.cs
builder.Services.Configure<EISSettings>(
    builder.Configuration.GetSection("EISIntegration"));

// Usage in service
public class EISIntegrationService
{
    private readonly EISSettings _settings;

    public EISIntegrationService(IOptions<EISSettings> options)
    {
        _settings = options.Value;
    }

    public async Task SendAsync()
    {
        var endpoint = _settings.Endpoints["Billing"];
        var timeout = TimeSpan.FromSeconds(_settings.Timeout);
        // Use settings...
    }
}
```

### Environment-Based Configuration

```csharp
// appsettings.json (base)
{
  "NServiceBus": {
    "TransportType": "Learning"
  }
}

// appsettings.Development.json (override for dev)
{
  "NServiceBus": {
    "TransportType": "Learning"
  }
}

// appsettings.Production.json (override for prod)
{
  "NServiceBus": {
    "TransportType": "AzureServiceBus"
  }
}

// Environment variable (highest priority)
export NServiceBus__TransportType=SqlServer
```

---

## Testing Patterns

### Unit Test: Validation Processor

```csharp
[TestFixture]
public class PolicyValidationProcessorTests
{
    private PolicyValidationProcessor _processor;

    [SetUp]
    public void Setup()
    {
        var logger = new Mock<ILogger<PolicyValidationProcessor>>();
        _processor = new PolicyValidationProcessor(logger.Object);
    }

    [Test]
    public async Task ValidateAsync_ValidPolicy_ReturnsSuccess()
    {
        // Arrange
        var validXml = @"
            <PolicyFeed transactionId='TXN-001'>
                <PolicyNumber>POL-2025-001234</PolicyNumber>
                <EffectiveDate>2025-01-01</EffectiveDate>
                <ExpirationDate>2026-01-01</ExpirationDate>
                <Coverages>
                    <Coverage type='Liability' />
                </Coverages>
            </PolicyFeed>";

        // Act
        var result = await _processor.ValidateAsync(validXml);

        // Assert
        Assert.IsTrue(result.IsValid);
        Assert.IsEmpty(result.Errors);
    }

    [Test]
    public async Task ValidateAsync_InvalidPolicyNumber_ReturnsError()
    {
        // Arrange
        var invalidXml = @"
            <PolicyFeed transactionId='TXN-001'>
                <PolicyNumber>INVALID</PolicyNumber>
                <EffectiveDate>2025-01-01</EffectiveDate>
                <ExpirationDate>2026-01-01</ExpirationDate>
            </PolicyFeed>";

        // Act
        var result = await _processor.ValidateAsync(invalidXml);

        // Assert
        Assert.IsFalse(result.IsValid);
        Assert.That(result.Errors, Contains.Item("Policy number must match format: POL-YYYY-NNNNNN"));
    }
}
```

### Integration Test: Saga

```csharp
[TestFixture]
public class FeedProcessingSagaTests
{
    private TestableMessageSession _session;
    private FeedProcessingSaga _saga;

    [SetUp]
    public void Setup()
    {
        _session = new TestableMessageSession();
        var logger = new Mock<ILogger<FeedProcessingSaga>>();
        var repo = new Mock<IFeedProcessingLogRepository>();

        _saga = new FeedProcessingSaga(logger.Object, repo.Object);
    }

    [Test]
    public async Task Handle_StartFeedProcessing_SendsValidationCommand()
    {
        // Arrange
        var message = new StartFeedProcessing
        {
            FeedId = Guid.NewGuid(),
            FeedType = FeedType.Policy,
            XmlContent = "<PolicyFeed>...</PolicyFeed>"
        };

        // Act
        await _saga.Handle(message, _session);

        // Assert
        var sentMessages = _session.SentMessages;
        Assert.AreEqual(1, sentMessages.Count);
        Assert.IsInstanceOf<ValidateFeed>(sentMessages[0]);

        var validateCommand = (ValidateFeed)sentMessages[0];
        Assert.AreEqual(message.FeedId, validateCommand.FeedId);
    }
}
```

### E2E Test: API to Saga Completion

```csharp
[TestFixture]
public class EndToEndTests
{
    private WebApplicationFactory<Program> _factory;
    private HttpClient _client;

    [SetUp]
    public void Setup()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [Test]
    public async Task SubmitFeed_ValidPolicy_CompletesSuccessfully()
    {
        // Arrange
        var request = new
        {
            xmlContent = File.ReadAllText("test-data/sample-policy-feed-valid.xml"),
            feedType = "Policy",
            feedIdentifier = "POL-2025-001"
        };

        // Act - Submit feed
        var response = await _client.PostAsJsonAsync("/api/feed", request);

        // Assert - Accepted
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<SubmitFeedResponse>();
        var feedId = result.FeedId;

        // Wait for processing (poll status)
        await Task.Delay(TimeSpan.FromSeconds(2));

        // Act - Check status
        var statusResponse = await _client.GetAsync($"/api/feed/{feedId}/status");

        // Assert - Completed
        Assert.AreEqual(HttpStatusCode.OK, statusResponse.StatusCode);

        var status = await statusResponse.Content.ReadFromJsonAsync<FeedStatusResponse>();
        Assert.AreEqual("Completed", status.Status);
    }
}
```

---

## Common Patterns Summary

### 1. Saga Orchestration
- Use for long-running distributed transactions
- Persist state to SQL Server
- Handle timeouts per stage
- Publish events for observability

### 2. Strategy + Factory
- Separate processor logic per feed type
- Discover implementations via DI
- Easy to add new feed types

### 3. Repository Pattern
- Abstract data access
- Easy to mock for testing
- Centralized data logic

### 4. Resilience (Polly)
- Retry with exponential backoff + jitter
- Circuit breaker to prevent cascade failures
- Configure once in Program.cs, use everywhere

### 5. Authentication
- Custom handler for API key validation
- Claims-based authorization
- Comprehensive logging

### 6. Validation
- FluentValidation for input validation
- XSD for schema validation
- Custom business rules per feed type
- XXE prevention

### 7. Configuration
- Strongly-typed options classes
- Environment-based overrides
- Secrets in environment variables or Key Vault

### 8. Testing
- Unit tests for processors
- Integration tests for sagas
- E2E tests for complete flow

---

*This reference document captures the key code patterns used throughout the system. Use it as a guide when implementing new features or debugging issues.*
