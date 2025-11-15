# Insurance EIS Integration System

A robust C# .NET 8 insurance integration system that processes XML feeds from a parent insurance company and integrates with the EIS (Enterprise Insurance Suite) billing system using NServiceBus saga pattern and Azure Service Bus for orchestration.

## Overview

This system provides a scalable, fault-tolerant solution for processing insurance data feeds through a multi-stage pipeline:

1. **Feed Reception** - Receives XML feeds via REST API
2. **Validation** - Parses and validates XML content
3. **Enrichment** - Enhances data using parent company SDK
4. **Mapping** - Transforms data to EIS format
5. **Execution** - Submits to EIS system

## Architecture

### Technology Stack

- **.NET 8** - Latest LTS version
- **NServiceBus 9.0** - Message-based orchestration
- **Azure Service Bus** - Reliable message transport
- **SQL Server** - Persistence and saga storage
- **Entity Framework Core 8.0** - Data access
- **Mapster** - Object mapping
- **Polly** - Resilience and fault handling
- **Serilog** - Structured logging
- **xUnit** - Unit and integration testing

### Project Structure

```
InsuranceEISIntegration/
├── src/
│   ├── InsuranceEIS.Domain/           # Domain entities, enums, interfaces
│   ├── InsuranceEIS.Messages/         # NServiceBus message contracts
│   ├── InsuranceEIS.Application/      # Business logic and services
│   ├── InsuranceEIS.Infrastructure/   # External integrations (EIS, Parent SDK)
│   ├── InsuranceEIS.Persistence/      # Database context and repositories
│   ├── InsuranceEIS.Saga/            # Saga implementations and handlers
│   ├── InsuranceEIS.Mapping/         # Mapster configurations
│   └── InsuranceEIS.API/             # REST API and hosting
├── tests/
│   ├── InsuranceEIS.UnitTests/       # Unit tests
│   └── InsuranceEIS.IntegrationTests/ # Integration tests
└── database/                          # SQL migration scripts
```

## Getting Started

### Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB or Express for development)
- Azure Service Bus namespace (or use Learning Transport for development)
- Visual Studio 2022 or VS Code

### Configuration

1. **Database Setup**

```bash
cd database
sqlcmd -S (localdb)\mssqllocaldb -i 001_InitialSchema.sql
```

Or use Entity Framework Core migrations:

```bash
cd src/InsuranceEIS.API
dotnet ef database update
```

2. **Configure appsettings.json**

Update the following sections in `src/InsuranceEIS.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=InsuranceEIS;Trusted_Connection=True;",
    "AzureServiceBus": "Endpoint=sb://your-namespace.servicebus.windows.net/..."
  },
  "ParentCompanySDK": {
    "ApiKey": "your-api-key",
    "BaseUrl": "https://api.parentcompany.com",
    "EnableCaching": true
  },
  "EISIntegration": {
    "Endpoints": {
      "Billing": "https://eis.example.com/api/billing",
      "Policy": "https://eis.example.com/api/policy"
    }
  }
}
```

### Running the Application

```bash
cd src/InsuranceEIS.API
dotnet run
```

The API will be available at `https://localhost:5001` (or configured port).

Access Swagger UI at `https://localhost:5001/swagger`

## Usage

### Submit a Feed

```http
POST /api/feed
Content-Type: application/json

{
  "feedIdentifier": "FEED-001",
  "xmlContent": "<PolicyFeed><PolicyNumber>POL-12345</PolicyNumber>...</PolicyFeed>"
}
```

Response:
```json
{
  "feedIdentifier": "FEED-001",
  "feedType": "Policy",
  "status": "Processing",
  "feedProcessingLogId": "guid"
}
```

### Check Feed Status

```http
GET /api/feed/{feedIdentifier}
```

Response:
```json
{
  "feedIdentifier": "FEED-001",
  "feedType": "Policy",
  "status": "Completed",
  "receivedAt": "2025-11-15T10:00:00Z",
  "completedAt": "2025-11-15T10:05:00Z",
  "retryCount": 0
}
```

### Health Check

```http
GET /health
```

## Saga Workflow

The system uses NServiceBus saga pattern to orchestrate the processing pipeline:

```
FeedReceived → Validation → Enrichment → Mapping → Execution → Completed
                    ↓            ↓           ↓          ↓
                  Failed      Failed      Failed    Failed
                    ↓            ↓           ↓          ↓
                 Retry/Compensate (with exponential backoff)
```

### Processing States

- **Received** - Feed accepted and queued
- **Validated** - XML parsed and validated
- **Enriched** - Data enriched from parent company SDK
- **Mapped** - Transformed to EIS format
- **Executed** - Submitted to EIS
- **Completed** - Processing successful
- **Failed** - Processing failed (with retry capability)

## Data Enrichment

The system enriches feed data by calling the parent company SDK:

- **Policy Details** - Full policy information
- **Customer Info** - Customer demographics and contact
- **Coverage Data** - Detailed coverage information

Enrichment supports:
- Parallel data fetching for performance
- Caching with configurable TTL
- Graceful degradation on partial failures
- Retry with exponential backoff

## Mapping

Mapping configurations are stored in the database and support:

- Field-level transformations
- Required field validation
- Default values
- Custom transform rules (uppercase, lowercase, dateformat, etc.)
- Version-specific mappings

## Error Handling & Resilience

### Retry Policies

- **Parent Company SDK**: Retry with jitter (3 attempts)
- **EIS API**: Circuit breaker + retry (5 failures trigger circuit)
- **Transient Errors**: Exponential backoff (2^retry seconds)
- **Permanent Errors**: Immediate failure with compensation

### Timeout Configuration

```json
{
  "SagaTimeouts": {
    "Validation": 60,
    "Enrichment": 180,
    "Mapping": 60,
    "Execution": 300
  }
}
```

## Monitoring & Observability

### Logging

Structured logging with Serilog to:
- Console (development)
- File (production) - Daily rolling
- Application Insights (production)

### Health Checks

- Database connectivity
- Azure Service Bus connectivity
- Parent Company SDK availability
- EIS API availability

### Metrics

- Processing time per stage
- Success/failure rates
- Retry counts
- Queue depths

## Testing

### Run Unit Tests

```bash
cd tests/InsuranceEIS.UnitTests
dotnet test
```

### Run Integration Tests

```bash
cd tests/InsuranceEIS.IntegrationTests
dotnet test
```

### Test Coverage

The solution includes:
- Service unit tests with mocking
- Saga unit tests using NServiceBus.Testing
- API integration tests
- Repository tests
- Mapping tests

## Extending the System

### Adding a New Feed Type

1. Add enum value to `FeedType.cs`
2. Add required fields validation in `XmlParserService.cs`
3. Add mapping configurations to database
4. Update EIS endpoint configuration
5. Deploy and test

### Adding Custom Transformations

1. Add transform rule in `MappingService.cs` `ApplyTransform` method
2. Create mapping configuration with the new rule
3. Test with sample data

## Security Considerations

- API authentication via OAuth2/JWT (configure in Program.cs)
- Secure storage of API keys (use Azure Key Vault in production)
- SQL injection prevention via parameterized queries
- Input validation on all endpoints
- Rate limiting (configure in Program.cs)

## Performance Optimization

- Database indexes on frequently queried fields
- Memory caching for enrichment data
- Parallel processing where possible
- Connection pooling for HTTP clients
- Batch processing support

## Deployment

### Azure Deployment

The system is designed for Azure deployment:

- **App Service** - Host the API
- **Azure Service Bus** - Message transport
- **Azure SQL Database** - Data persistence
- **Application Insights** - Monitoring
- **Key Vault** - Secrets management

### Docker Support

Build and run with Docker:

```bash
docker build -t insurance-eis-api .
docker run -p 5000:80 insurance-eis-api
```

## Contributing

1. Create a feature branch
2. Make your changes
3. Add/update tests
4. Ensure all tests pass
5. Submit a pull request

## License

Copyright © 2025. All rights reserved.

## Support

For issues and questions:
- Create an issue in the repository
- Contact the development team
- Check the documentation in `/docs`

## Roadmap

- [ ] Add support for batch feed processing
- [ ] Implement event sourcing for audit trail
- [ ] Add GraphQL API
- [ ] Support for additional feed types
- [ ] Real-time dashboard for monitoring
- [ ] Automated compensation workflows
- [ ] Integration with additional EIS modules

## Version History

### 1.0.0 (2025-11-15)
- Initial release
- Support for Policy, Billing, Claims, Payment feeds
- NServiceBus saga orchestration
- Parent company SDK integration
- EIS API integration
- Comprehensive error handling and retry logic
