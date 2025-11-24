# Insurance EIS Integration System - Solution Architecture

## 📋 Table of Contents

- [Executive Summary](#executive-summary)
- [Solution Overview](#solution-overview)
- [Architecture Diagram](#architecture-diagram)
- [Project Structure](#project-structure)
- [Technology Stack](#technology-stack)
- [Processing Flow](#processing-flow)
- [Key Design Patterns](#key-design-patterns)
- [External Dependencies](#external-dependencies)
- [Data Flow](#data-flow)
- [Deployment Architecture](#deployment-architecture)

---

## Executive Summary

**Insurance EIS Integration System** is a production-ready .NET 8 middleware solution that processes XML insurance feeds from a parent company and integrates them with an Enterprise Insurance Suite (EIS) billing system.

### Key Capabilities

- ✅ **Multi-stage processing pipeline** with validation, enrichment, mapping, and execution
- ✅ **NServiceBus saga orchestration** for reliable, distributed transaction handling
- ✅ **Azure Service Bus** messaging for scalability and fault tolerance
- ✅ **Generic extensibility framework** for adding new feed types without code changes
- ✅ **Comprehensive error handling** with retry policies and circuit breakers
- ✅ **Parent company SDK integration** with intelligent caching
- ✅ **Database-driven configuration** for field mappings and business rules

### Business Value

| Capability | Value |
|------------|-------|
| **Feed Processing** | Processes Policy, Billing, Claims, Payment, Endorsement, Cancellation, Renewal feeds |
| **Data Enrichment** | Enhances feeds with Policy, Customer, and Coverage data from parent company |
| **EIS Integration** | Seamless integration with multiple EIS modules |
| **Reliability** | Automatic retries, timeouts, and compensation logic |
| **Extensibility** | Add new feed types in ~30 minutes |
| **Observability** | Full audit trail and health monitoring |

---

## Solution Overview

### What This Solution Does

```
┌─────────────────────────────────────────────────────────────────┐
│                    INSURANCE EIS INTEGRATION                    │
│                                                                 │
│  Parent Company XML Feeds  →  Process & Enrich  →  EIS System  │
│                                                                 │
│  • Policy Feeds            →  Validation        →  Billing     │
│  • Billing Feeds           →  Enrichment        →  Policy      │
│  • Claims Feeds            →  Mapping           →  Claims      │
│  • Payment Feeds           →  Execution         →  Payment     │
│  • Custom Feeds            →  Audit             →  Custom      │
└─────────────────────────────────────────────────────────────────┘
```

### Core Workflow

1. **Receive XML Feed** - API endpoint or message queue receives insurance feed
2. **Validate** - Parse XML and validate required fields
3. **Enrich** - Call parent company SDK to get additional data
4. **Map** - Transform to EIS format using database-driven mappings
5. **Execute** - Submit to appropriate EIS endpoint
6. **Audit** - Log all steps and outcomes

---

## Architecture Diagram

### High-Level Architecture

```
┌──────────────────────────────────────────────────────────────────────┐
│                         EXTERNAL SYSTEMS                             │
├──────────────────────────────────────────────────────────────────────┤
│                                                                      │
│  ┌─────────────────┐              ┌─────────────────┐              │
│  │ Parent Company  │              │   EIS System    │              │
│  │      SDK        │              │   (Billing)     │              │
│  │  • Policy API   │              │  • Policy API   │              │
│  │  • Customer API │              │  • Billing API  │              │
│  │  • Coverage API │              │  • Claims API   │              │
│  └────────┬────────┘              └────────▲────────┘              │
│           │                                │                        │
└───────────┼────────────────────────────────┼────────────────────────┘
            │                                │
            │                                │
┌───────────▼────────────────────────────────┼────────────────────────┐
│                    INSURANCE EIS MIDDLEWARE                          │
├──────────────────────────────────────────────────────────────────────┤
│                                                                      │
│  ┌────────────────────────────────────────────────────────────┐    │
│  │                    API Layer (REST)                        │    │
│  │  • FeedController - Submit/Check feeds                     │    │
│  │  • Health Checks - System status                           │    │
│  │  • Swagger/OpenAPI - Documentation                         │    │
│  └─────────────────────────┬──────────────────────────────────┘    │
│                            │                                       │
│                            ▼                                       │
│  ┌────────────────────────────────────────────────────────────┐    │
│  │              NServiceBus Saga Orchestration                │    │
│  │                                                            │    │
│  │  ProcessInsuranceFeedSaga (Generic Orchestrator)           │    │
│  │  • Manages workflow state                                  │    │
│  │  • Handles timeouts                                        │    │
│  │  • Implements compensation logic                           │    │
│  └─────────────────────────┬──────────────────────────────────┘    │
│                            │                                       │
│                            ▼                                       │
│  ┌────────────────────────────────────────────────────────────┐    │
│  │              ProcessorFactory (Strategy Pattern)           │    │
│  │  • Selects appropriate processor based on FeedType         │    │
│  │  • Dependency Injection based discovery                    │    │
│  └───┬──────────┬──────────┬──────────┬───────────────────────┘    │
│      │          │          │          │                           │
│      ▼          ▼          ▼          ▼                           │
│  ┌────────┐ ┌────────┐ ┌────────┐ ┌────────┐                     │
│  │Validate│ │Enrich  │ │  Map   │ │Execute │                     │
│  │Proceso │ │Proceso │ │Proceso │ │Proceso │                     │
│  └────────┘ └────────┘ └────────┘ └────────┘                     │
│                                                                      │
│  ┌────────────────────────────────────────────────────────────┐    │
│  │                  Data Access Layer                         │    │
│  │  • Entity Framework Core                                   │    │
│  │  • Repository Pattern                                      │    │
│  │  • SQL Server Persistence                                 │    │
│  └────────────────────────┬──────────────────────────────────┘    │
│                            │                                        │
└────────────────────────────┼────────────────────────────────────────┘
                             │
                             ▼
                    ┌─────────────────┐
                    │  SQL Server DB  │
                    │  • Saga State   │
                    │  • Feed Logs    │
                    │  • Mappings     │
                    │  • Audit Trail  │
                    └─────────────────┘

┌──────────────────────────────────────────────────────────────────────┐
│                      MESSAGE INFRASTRUCTURE                          │
├──────────────────────────────────────────────────────────────────────┤
│  Azure Service Bus                                                   │
│  • Commands (ValidateFeed, EnrichFeed, MapFeed, ExecuteEIS)        │
│  • Events (ValidationCompleted, EnrichmentCompleted, etc.)          │
│  • Timeouts (ProcessingTimeout)                                     │
└──────────────────────────────────────────────────────────────────────┘
```

---

## Project Structure

The solution follows **Clean Architecture** principles with clear separation of concerns:

```
InsuranceEISIntegration/
├── src/
│   ├── InsuranceEIS.Domain/           # Core business entities (no dependencies)
│   ├── InsuranceEIS.Messages/         # NServiceBus message contracts
│   ├── InsuranceEIS.Application/      # Business logic and orchestration
│   ├── InsuranceEIS.Infrastructure/   # External system integrations
│   ├── InsuranceEIS.Persistence/      # Data access and repositories
│   ├── InsuranceEIS.Saga/            # NServiceBus saga implementations
│   ├── InsuranceEIS.Mapping/         # Object mapping configurations
│   └── InsuranceEIS.API/             # Web API and application host
├── tests/
│   ├── InsuranceEIS.UnitTests/       # Unit tests
│   └── InsuranceEIS.IntegrationTests/ # Integration tests
├── database/                          # SQL migration scripts
└── docs/                              # Documentation
```

### Dependency Flow

```
API → Saga → Application → Domain
 ↓      ↓         ↓
Infrastructure  Persistence
     ↓              ↓
  Messages    (no dependencies)
```

---

## Technology Stack

### Core Technologies

| Technology | Version | Purpose |
|------------|---------|---------|
| **.NET** | 8.0 | Application framework |
| **C#** | 12.0 | Programming language |
| **NServiceBus** | 9.0 | Message-based orchestration |
| **Azure Service Bus** | Latest | Message transport |
| **SQL Server** | 2019+ | Data persistence |
| **Entity Framework Core** | 8.0 | ORM and data access |

### Key Libraries

| Library | Purpose |
|---------|---------|
| **Serilog** | Structured logging |
| **Polly** | Resilience and retry policies |
| **Mapster** | Object-to-object mapping |
| **FluentValidation** | Input validation |
| **Swashbuckle** | API documentation (Swagger) |
| **xUnit** | Unit testing framework |
| **Moq** | Mocking framework |
| **FluentAssertions** | Test assertions |

---

## Processing Flow

### Complete Feed Processing Journey

```
1. FEED RECEPTION
   ├─ HTTP POST to /api/feed
   ├─ XML content validation
   ├─ Feed type identification
   └─ Create FeedProcessingLog in database
         ├─ Status: Received
         └─ Generate unique FeedIdentifier

2. SAGA INITIATION
   ├─ Publish FeedReceivedEvent to Azure Service Bus
   ├─ ProcessInsuranceFeedSaga starts
   └─ Set timeout for validation step (60s)

3. VALIDATION STAGE
   ├─ ValidateFeedCommand sent
   ├─ ProcessorFactory selects validator
   │    └─ Based on FeedType (Policy/Billing/Claims)
   ├─ XmlParserService parses XML
   ├─ Validate required fields
   ├─ Parse all XML elements
   └─ Publish ValidationCompletedEvent
         ├─ If valid: Continue to enrichment
         └─ If invalid: Mark as failed, retry if transient

4. ENRICHMENT STAGE
   ├─ EnrichFeedCommand sent
   ├─ ProcessorFactory selects enrichment processor
   ├─ DataEnrichmentService orchestrates:
   │    ├─ GetPolicyDetails from Parent SDK (cached 60min)
   │    ├─ GetCustomerInfo from Parent SDK (cached 60min)
   │    └─ GetCoverageData from Parent SDK (cached 60min)
   ├─ Parallel data fetching for performance
   ├─ Validate enriched data completeness
   └─ Publish EnrichmentCompletedEvent
         └─ Set timeout for mapping (60s)

5. MAPPING STAGE
   ├─ MapFeedCommand sent
   ├─ ProcessorFactory selects mapping processor
   ├─ Load mapping configurations from database
   │    └─ Filter by FeedType and IsActive = true
   ├─ Apply transformations:
   │    ├─ Field-level mappings
   │    ├─ Data type conversions
   │    ├─ Format transformations (date, uppercase, etc.)
   │    └─ Default value application
   └─ Publish MappingCompletedEvent
         └─ Set timeout for execution (300s)

6. EXECUTION STAGE
   ├─ ExecuteEISIntegrationCommand sent
   ├─ ProcessorFactory selects execution processor
   ├─ EISIntegrationService:
   │    ├─ Select endpoint based on FeedType
   │    ├─ Apply Polly resilience policies:
   │    │    ├─ Retry with exponential backoff (3 attempts)
   │    │    └─ Circuit breaker (5 failures = 30s break)
   │    └─ HTTP POST to EIS API
   └─ Publish EISExecutionCompletedEvent
         ├─ If successful: Mark as Completed
         └─ If failed: Retry or compensate

7. COMPLETION
   ├─ Update FeedProcessingLog
   │    ├─ Status: Completed
   │    ├─ CompletedAt: timestamp
   │    └─ EISResponse: API response
   ├─ Create ProcessingAudit records
   └─ Saga marks as complete

ERROR HANDLING (at any stage)
   ├─ Classify error:
   │    ├─ Transient (network, timeout) → Retry
   │    └─ Permanent (validation, business) → Fail
   ├─ If retryable:
   │    ├─ Increment retry count
   │    ├─ Apply exponential backoff (2^retry seconds)
   │    └─ Retry up to 3 times
   └─ If non-retryable or max retries exceeded:
         ├─ Mark as Failed
         ├─ Log to IntegrationErrorLog
         └─ Publish ProcessingFailedEvent
```

---

## Key Design Patterns

### 1. **Saga Pattern** (NServiceBus)
- **Purpose**: Orchestrate long-running, distributed transactions
- **Implementation**: `ProcessInsuranceFeedSaga`
- **Benefits**:
  - State persistence across steps
  - Automatic timeout handling
  - Compensation logic for failures
  - Message correlation

### 2. **Strategy Pattern**
- **Purpose**: Select algorithm at runtime based on feed type
- **Implementation**: `IFeedProcessor<TInput, TOutput>` with `SupportsType(FeedType)`
- **Benefits**:
  - Feed-specific processing logic
  - Easy to add new feed types
  - Open/Closed principle

### 3. **Factory Pattern**
- **Purpose**: Create appropriate processor based on feed type
- **Implementation**: `ProcessorFactory`
- **Benefits**:
  - Centralized processor selection
  - DI-based discovery
  - Runtime extensibility

### 4. **Repository Pattern**
- **Purpose**: Abstract data access logic
- **Implementation**: `IRepository<T>` with specialized repositories
- **Benefits**:
  - Unit testable
  - Database-agnostic
  - Clean separation

### 5. **Circuit Breaker Pattern** (Polly)
- **Purpose**: Prevent cascading failures
- **Implementation**: `ResiliencePolicies.GetCircuitBreakerPolicy()`
- **Benefits**:
  - Fail fast when external system is down
  - Automatic recovery
  - System stability

### 6. **Retry Pattern** (Polly)
- **Purpose**: Handle transient failures
- **Implementation**: `ResiliencePolicies.GetRetryPolicy()` with jitter
- **Benefits**:
  - Automatic recovery from temporary issues
  - Exponential backoff
  - Prevents thundering herd

---

## External Dependencies

### 1. **Parent Company SDK**
- **Purpose**: Retrieve Policy, Customer, and Coverage data
- **Protocol**: HTTP REST API (wrapped in SDK)
- **Authentication**: API Key
- **Caching**: 60-minute in-memory cache
- **Resilience**: Retry with jitter (3 attempts)

### 2. **EIS System**
- **Purpose**: Create/update billing, policy, claims records
- **Protocol**: HTTP REST API
- **Authentication**: OAuth2 / JWT (configurable)
- **Endpoints**:
  - `/api/billing` - Billing operations
  - `/api/policy` - Policy operations
  - `/api/claims` - Claims operations
  - `/api/payment` - Payment operations
- **Resilience**: Circuit breaker + retry

### 3. **Azure Service Bus**
- **Purpose**: Reliable message transport
- **Usage**:
  - Commands (point-to-point)
  - Events (pub/sub)
  - Saga persistence
- **Features**: At-least-once delivery, dead-letter queues

### 4. **SQL Server**
- **Purpose**: Data persistence
- **Databases**:
  - Application data (feeds, mappings, audit)
  - Saga state (NServiceBus managed)
- **Features**: Transactions, indexes, constraints

---

## Data Flow

### Data Transformation Journey

```
1. RAW XML (Input)
   <PolicyFeed>
     <PolicyNumber>POL-12345</PolicyNumber>
     <EffectiveDate>2025-01-01</EffectiveDate>
   </PolicyFeed>

2. PARSED DATA (After Validation)
   {
     "PolicyNumber": "POL-12345",
     "EffectiveDate": "2025-01-01",
     "RootElement": "PolicyFeed"
   }

3. ENRICHED DATA (After Enrichment)
   {
     "FeedIdentifier": "FEED-001",
     "OriginalData": { ... },
     "PolicyDetails": {
       "PolicyNumber": "POL-12345",
       "PolicyHolderName": "John Doe",
       "Premium": 1200.00,
       "Coverages": [...]
     },
     "CustomerInfo": {
       "CustomerId": "CUST-123",
       "FirstName": "John",
       "LastName": "Doe",
       "Email": "john@example.com"
     }
   }

4. MAPPED DATA (After Mapping)
   {
     "policyNumber": "POL-12345",
     "policyHolderName": "John Doe",
     "effectiveDate": "2025-01-01",
     "expirationDate": "2026-01-01",
     "premium": 1200.00
   }

5. EIS RESPONSE (After Execution)
   {
     "success": true,
     "transactionId": "EIS-TXN-789",
     "message": "Policy created successfully"
   }
```

---

## Deployment Architecture

### Recommended Azure Deployment

```
┌─────────────────────────────────────────────────────────┐
│                    Azure Cloud                          │
├─────────────────────────────────────────────────────────┤
│                                                         │
│  ┌──────────────────┐      ┌──────────────────┐        │
│  │  App Service     │      │  App Service     │        │
│  │  (Primary)       │◄────►│  (Secondary)     │        │
│  │  InsuranceEIS.API│      │  InsuranceEIS.API│        │
│  └────────┬─────────┘      └────────┬─────────┘        │
│           │                         │                   │
│           └────────┬────────────────┘                   │
│                    │                                    │
│        ┌───────────▼───────────┐                        │
│        │  Azure Service Bus    │                        │
│        │  • Commands Queue     │                        │
│        │  • Events Topic       │                        │
│        │  • DLQ               │                        │
│        └───────────┬───────────┘                        │
│                    │                                    │
│        ┌───────────▼───────────┐                        │
│        │  Azure SQL Database   │                        │
│        │  • Application Data   │                        │
│        │  • Saga State        │                        │
│        │  • Auto-failover     │                        │
│        └───────────────────────┘                        │
│                                                         │
│  ┌──────────────────────────────────────────┐          │
│  │  Application Insights                    │          │
│  │  • Logging  • Metrics  • Alerts         │          │
│  └──────────────────────────────────────────┘          │
│                                                         │
│  ┌──────────────────────────────────────────┐          │
│  │  Key Vault                               │          │
│  │  • Connection Strings  • API Keys       │          │
│  └──────────────────────────────────────────┘          │
│                                                         │
└─────────────────────────────────────────────────────────┘
```

### Scaling Strategy

- **Horizontal Scaling**: Multiple API instances behind load balancer
- **Message Processing**: NServiceBus handles concurrent message processing
- **Database**: Azure SQL with read replicas for reporting
- **Caching**: Distributed cache (Redis) for production

---

## Performance Characteristics

### Throughput

- **API**: ~1000 requests/second per instance
- **Saga Processing**: ~500 feeds/minute per instance
- **Database**: ~10,000 transactions/second

### Latency

| Operation | Typical | Max (with retries) |
|-----------|---------|-------------------|
| Feed Submit | 50ms | 200ms |
| Validation | 100ms | 500ms |
| Enrichment | 500ms | 3 minutes |
| Mapping | 50ms | 1 minute |
| Execution | 1s | 5 minutes |
| **Total** | **2-3s** | **9 minutes** |

---

## Monitoring & Observability

### Health Checks
- `/health` - Overall system health
- Database connectivity
- Azure Service Bus connectivity
- Parent Company SDK availability
- EIS API availability

### Metrics (Application Insights)
- Feed processing rate
- Success/failure ratio
- Processing time per stage
- Retry counts
- Error rates by type

### Alerts
- High error rate
- Long processing times
- External dependency failures
- Queue depth thresholds

---

## Security

- **API Authentication**: OAuth2 / JWT
- **Database**: Encrypted at rest and in transit
- **Secrets**: Azure Key Vault
- **Network**: Private endpoints, VNet integration
- **Audit**: Complete audit trail in database

---

## For More Information

- **Extensibility**: See `/docs/EXTENSIBILITY_GUIDE.md`
- **Adding Feed Types**: See `/docs/ADDING_NEW_FEED_TYPE_EXAMPLE.md`
- **Project Details**: See `PROJECT_OVERVIEW.md` in each project folder
- **Setup Guide**: See root `/README.md`

---

**Document Version**: 1.0
**Last Updated**: 2025-11-15
**Maintained By**: Development Team
