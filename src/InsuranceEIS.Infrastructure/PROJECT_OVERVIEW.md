# InsuranceEIS.Infrastructure - Project Overview

## Purpose

**InsuranceEIS.Infrastructure** handles all **external system integrations**:
- Parent Company SDK wrapper
- EIS API clients
- Resilience policies (Polly)
- HTTP client configuration

## Key Responsibilities

- ✅ Parent Company SDK integration with caching
- ✅ EIS REST API clients
- ✅ Retry policies with exponential backoff
- ✅ Circuit breaker pattern
- ✅ HTTP client factory configuration
- ✅ External service health checks

## Project Structure

```
InsuranceEIS.Infrastructure/
├── Configuration/
│   ├── ParentCompanySettings.cs    # SDK configuration
│   └── EISSettings.cs              # EIS API configuration
├── ParentCompany/
│   └── ParentCompanyService.cs     # SDK wrapper with caching
├── EIS/
│   ├── EISIntegrationService.cs    # EIS HTTP client
│   └── Models/
│       ├── EISPolicyRequest.cs
│       ├── EISBillingRequest.cs
│       └── EISResponse.cs
└── Resilience/
    └── ResiliencePolicies.cs       # Polly policies
```

---

## Core Components

### 1. **Parent Company Service**

Wrapper around parent company SDK with intelligent caching.

```csharp
public class ParentCompanyService : IParentCompanyService
{
    public async Task<PolicyDetails?> GetPolicyDetailsAsync(string policyNumber, ...)
    {
        var cacheKey = $"policy_{policyNumber}";

        // Check cache first (60-minute TTL)
        if (_cache.TryGetValue(cacheKey, out PolicyDetails? cached))
            return cached;

        // Call SDK
        var policyDetails = await CallParentSDK(policyNumber);

        // Cache result
        _cache.Set(cacheKey, policyDetails, TimeSpan.FromMinutes(60));

        return policyDetails;
    }
}
```

**Methods:**
- `GetPolicyDetailsAsync()` - Retrieve policy data
- `GetCustomerInfoAsync()` - Retrieve customer data
- `GetCoverageDataAsync()` - Retrieve coverage data
- `HealthCheckAsync()` - Check SDK availability

**Caching Strategy:**
- **TTL**: 60 minutes (configurable)
- **Storage**: IMemoryCache
- **Keys**: `policy_{number}`, `customer_{id}`, `coverage_{id}`

---

### 2. **EIS Integration Service**

HTTP client for EIS API with Polly resilience.

```csharp
public class EISIntegrationService : IEISIntegrationService
{
    public async Task<(bool IsSuccessful, string? Response, string? ErrorMessage)>
        ExecuteAsync(object mappedData, FeedType feedType, ...)
    {
        var endpoint = GetEndpointForFeedType(feedType);
        var httpClient = _httpClientFactory.CreateClient("EISClient");

        var response = await httpClient.PostAsJsonAsync(endpoint, mappedData);

        if (response.IsSuccessStatusCode)
        {
            var eisResponse = await response.Content.ReadFromJsonAsync<EISResponse>();
            return (true, JsonSerializer.Serialize(eisResponse), null);
        }
        else
        {
            var error = await response.Content.ReadAsStringAsync();
            return (false, null, $"EIS API returned {response.StatusCode}: {error}");
        }
    }
}
```

**Endpoints** (from configuration):
```json
{
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy",
      "Claims": "https://eis.example.com/api/claims",
      "Payment": "https://eis.example.com/api/payment"
    }
  }
}
```

---

### 3. **Resilience Policies**

Polly policies for fault tolerance.

#### Retry Policy
```csharp
public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(ILogger logger)
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: retryAttempt =>
                TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)) +  // Exponential backoff
                TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1000)),  // Jitter
            onRetry: (outcome, timespan, retryCount, context) =>
            {
                logger.LogWarning("Retry {RetryCount} after {Delay}s",
                    retryCount, timespan.TotalSeconds);
            });
}
```

**Retry Schedule:**
- Attempt 1: Wait 2s + jitter
- Attempt 2: Wait 4s + jitter
- Attempt 3: Wait 8s + jitter
- Then fail

#### Circuit Breaker Policy
```csharp
public static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(ILogger logger)
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(
            handledEventsAllowedBeforeBreaking: 5,  // Open after 5 failures
            durationOfBreak: TimeSpan.FromSeconds(30),  // Stay open for 30s
            onBreak: (outcome, duration) =>
            {
                logger.LogError("Circuit breaker opened for {Duration}s", duration.TotalSeconds);
            },
            onReset: () =>
            {
                logger.LogInformation("Circuit breaker reset");
            });
}
```

**Circuit States:**
- **Closed**: Normal operation
- **Open**: Fail fast (after 5 failures)
- **Half-Open**: Test if service recovered

#### Combined Policy
```csharp
public static IAsyncPolicy<HttpResponseMessage> GetCombinedPolicy(ILogger logger)
{
    var retry = GetRetryPolicy(logger);
    var circuitBreaker = GetCircuitBreakerPolicy(logger);

    return Policy.WrapAsync(retry, circuitBreaker);  // Wrap for both protections
}
```

---

### 4. **Configuration Models**

#### ParentCompanySettings
```csharp
public class ParentCompanySettings
{
    public string ApiKey { get; set; }
    public string BaseUrl { get; set; }
    public int Timeout { get; set; } = 30;
    public int MaxRetries { get; set; } = 3;
    public bool EnableCaching { get; set; } = true;
    public int CacheDurationMinutes { get; set; } = 60;
}
```

#### EISSettings
```csharp
public class EISSettings
{
    public Dictionary<string, string> Endpoints { get; set; }
    public string ApiKey { get; set; }
    public int Timeout { get; set; } = 60;
    public int MaxRetries { get; set; } = 3;
    public string AuthenticationEndpoint { get; set; }
    public string ClientId { get; set; }
    public string ClientSecret { get; set; }
}
```

---

### 5. **EIS Request Models**

#### EISPolicyRequest
```csharp
public class EISPolicyRequest
{
    public string PolicyNumber { get; set; }
    public string PolicyHolderName { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpirationDate { get; set; }
    public decimal Premium { get; set; }
    public List<EISCoverage> Coverages { get; set; }
}
```

#### EISResponse
```csharp
public class EISResponse
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public string TransactionId { get; set; }
    public Dictionary<string, object> Data { get; set; }
}
```

---

## HTTP Client Configuration

### Registration in Program.cs
```csharp
builder.Services.AddHttpClient("EISClient", client =>
{
    var eisSettings = builder.Configuration.GetSection("EISIntegration").Get<EISSettings>();
    client.BaseAddress = new Uri(eisSettings.Endpoints["Billing"]);
    client.Timeout = TimeSpan.FromSeconds(60);
})
.AddPolicyHandler((services, request) =>
    ResiliencePolicies.GetCombinedPolicy(services.GetRequiredService<ILogger<Program>>()));
```

**Benefits:**
- Connection pooling
- DNS refresh
- Polly integration
- Centralized configuration

---

## Error Handling

### Transient vs. Permanent Errors

**Transient** (Retry):
- Network timeouts
- HTTP 5xx errors
- HTTP 408 (Request Timeout)
- Connection failures

**Permanent** (Don't Retry):
- HTTP 4xx errors (except 408)
- Validation errors
- Authorization errors
- Business logic errors

```csharp
HttpPolicyExtensions.HandleTransientHttpError()  // Handles transient only
```

---

## Testing

### Mocking External Services

```csharp
[Fact]
public async Task ParentCompanyService_GetPolicyDetails_UsesCaching()
{
    // Arrange
    var cacheMock = new Mock<IMemoryCache>();
    var service = new ParentCompanyService(cacheMock.Object, _logger, _settings);

    // Act
    var result1 = await service.GetPolicyDetailsAsync("POL-123");
    var result2 = await service.GetPolicyDetailsAsync("POL-123");

    // Assert - SDK called only once, second call uses cache
    _sdkMock.Verify(x => x.GetPolicy("POL-123"), Times.Once);
}
```

### Testing Retry Logic

```csharp
[Fact]
public async Task EISService_TransientError_Retries()
{
    // Arrange - Fail twice, then succeed
    _httpClientMock
        .SetupSequence(x => x.PostAsync(...))
        .ThrowsAsync(new HttpRequestException())
        .ThrowsAsync(new HttpRequestException())
        .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));

    // Act
    var result = await _eisService.ExecuteAsync(...);

    // Assert
    result.IsSuccessful.Should().BeTrue();
    _httpClientMock.Verify(x => x.PostAsync(...), Times.Exactly(3));
}
```

---

## Performance

### Caching Impact
- **Without caching**: ~500ms per SDK call
- **With caching**: ~5ms per cached call
- **Cache hit rate**: ~70-80% in production

### Circuit Breaker Impact
- **Prevents cascade failures** when external service is down
- **Fail fast** during outages (no waiting for timeouts)
- **Automatic recovery** when service comes back

---

## Dependencies

- **InsuranceEIS.Domain** - Interfaces and models
- **InsuranceEIS.Application** - Service interfaces
- **Polly** - Resilience policies
- **Microsoft.Extensions.Http.Polly** - HTTP client integration
- **Microsoft.Extensions.Caching.Memory** - In-memory caching

---

## Configuration Example

```json
{
  "ParentCompanySDK": {
    "ApiKey": "your-api-key",
    "BaseUrl": "https://api.parentcompany.com",
    "Timeout": 30,
    "MaxRetries": 3,
    "EnableCaching": true,
    "CacheDurationMinutes": 60
  },
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy"
    },
    "ApiKey": "eis-api-key",
    "Timeout": 60,
    "ClientId": "your-client-id",
    "ClientSecret": "your-secret"
  }
}
```

---

## Best Practices

1. ✅ Always use HttpClientFactory (never `new HttpClient()`)
2. ✅ Apply Polly policies to all external calls
3. ✅ Cache expensive SDK calls
4. ✅ Log all external call attempts and results
5. ✅ Use typed HttpClient for complex scenarios
6. ✅ Implement health checks for all dependencies
7. ✅ Monitor circuit breaker state

---

**Project Type**: Class Library (.NET 8)
**Dependencies**: Domain, Application, Polly, Http.Polly
**Target Framework**: net8.0
