// =============================================================================
// Insurance EIS Integration System - Main Entry Point
// =============================================================================
// This is the main entry point for the Insurance EIS Integration middleware.
// It configures dependency injection, NServiceBus messaging, logging, and
// health checks for processing insurance feeds from a parent company and
// integrating them with the EIS (Enterprise Insurance Suite) system.
// =============================================================================

using FluentValidation;
using FluentValidation.AspNetCore;
using InsuranceEIS.API;
using InsuranceEIS.API.Authentication;
using InsuranceEIS.API.Validators;
using InsuranceEIS.Application.DependencyInjection;
using InsuranceEIS.Application.Factories;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Factories;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Application.Processors;
using InsuranceEIS.Application.Services;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Domain.Models.Billable;
using InsuranceEIS.Domain.Models.Feeds;
using InsuranceEIS.Infrastructure.Configuration;
using InsuranceEIS.Infrastructure.EIS;
using InsuranceEIS.Infrastructure.ParentCompany;
using InsuranceEIS.Infrastructure.Persistence;
using InsuranceEIS.Infrastructure.Persistence.Repositories;
using InsuranceEIS.Infrastructure.Resilience;
using InsuranceEIS.Mapping;
using InsuranceEIS.Persistence;
using InsuranceEIS.Persistence.Repositories;
using InsuranceEIS.Saga;
using InsuranceEIS.Saga.Handlers;
using Microsoft.EntityFrameworkCore;
using NServiceBus;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
// LOGGING CONFIGURATION (Serilog)
// =============================================================================
// Configure structured logging with multiple sinks:
// - Console: For local development visibility
// - File: Daily rolling logs for troubleshooting
// - Configuration: Additional sinks (like Application Insights) via appsettings.json
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration) // Read additional configuration from appsettings.json
    .Enrich.FromLogContext()                       // Add contextual information to logs
    .WriteTo.Console()                              // Write to console for development
    .WriteTo.File("logs/insuranceeis-.txt", rollingInterval: RollingInterval.Day) // Daily log files
    .CreateLogger();

// Replace default logger with Serilog
builder.Host.UseSerilog();

// =============================================================================
// ASP.NET CORE MVC & API DOCUMENTATION
// =============================================================================
builder.Services.AddControllers();           // Add MVC controllers for REST API
builder.Services.AddEndpointsApiExplorer();  // API endpoint discovery for Swagger
builder.Services.AddSwaggerGen();            // Swagger/OpenAPI documentation generation

// =============================================================================
// INPUT VALIDATION (FluentValidation)
// =============================================================================
// Add FluentValidation for comprehensive input validation
// Automatically validates all incoming requests before controller actions execute
builder.Services.AddFluentValidationAutoValidation();  // Enable automatic validation
builder.Services.AddFluentValidationClientsideAdapters(); // Optional: client-side validation
builder.Services.AddValidatorsFromAssemblyContaining<SubmitFeedRequestValidator>(); // Register all validators

// =============================================================================
// API KEY AUTHENTICATION
// =============================================================================
// Configure API key authentication for securing API endpoints
// Clients must provide a valid API key in the X-API-Key header
builder.Services.Configure<ApiKeySettings>(
    builder.Configuration.GetSection("ApiKeyAuthentication")); // Load API key configuration

builder.Services.AddAuthentication(ApiKeyAuthenticationOptions.DefaultScheme)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationOptions.DefaultScheme,
        options =>
        {
            options.HeaderName = "X-API-Key"; // API key header name
        });

builder.Services.AddAuthorization(); // Enable authorization middleware

// =============================================================================
// CONFIGURATION SETTINGS
// =============================================================================
// Bind strongly-typed configuration sections from appsettings.json
// This uses the Options pattern for accessing configuration throughout the application
builder.Services.Configure<ParentCompanySettings>(
    builder.Configuration.GetSection("ParentCompanySDK"));  // Parent company SDK settings (API key, base URL, caching)
builder.Services.Configure<EISSettings>(
    builder.Configuration.GetSection("EISIntegration"));    // EIS integration settings (endpoints, API key)

// =============================================================================
// DATABASE CONFIGURATION (Entity Framework Core)
// =============================================================================
// Configure SQL Server database context for:
// - Feed processing logs and audit trails
// - Mapping configurations (database-driven field mappings)
// - Enrichment cache (60-minute TTL for parent company data)
// - Integration error logs
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// =============================================================================
// REPOSITORY PATTERN REGISTRATION
// =============================================================================
// Register repositories for data access abstraction
// Using Scoped lifetime since they depend on DbContext (also scoped)
builder.Services.AddScoped<IFeedProcessingLogRepository, FeedProcessingLogRepository>();         // Feed lifecycle tracking
builder.Services.AddScoped<IMappingConfigurationRepository, MappingConfigurationRepository>();   // Database-driven field mappings
builder.Services.AddScoped<IEnrichmentCacheRepository, EnrichmentCacheRepository>();             // Cached parent company data

// =============================================================================
// APPLICATION SERVICES
// =============================================================================
// Register core business logic services
// All services are Scoped to ensure they're created per HTTP request
builder.Services.AddScoped<IXmlParserService, XmlParserService>();               // XML parsing and validation
builder.Services.AddScoped<IXsdValidationService, XsdValidationService>();       // XSD schema validation
builder.Services.AddScoped<IDataEnrichmentService, DataEnrichmentService>();     // Orchestrates data enrichment from parent SDK
builder.Services.AddScoped<IMappingService, MappingService>();                   // Field mapping and transformation
builder.Services.AddScoped<IParentCompanyService, ParentCompanyService>();       // Parent company SDK wrapper with caching
builder.Services.AddScoped<IEISIntegrationService, EISIntegrationService>();     // EIS REST API client

// =============================================================================
// PROCESSOR FACTORY (Strategy + Factory Pattern)
// =============================================================================
// Register the ProcessorFactory as Singleton - it's thread-safe and stateless
// The factory uses dependency injection to discover all registered processors
// and selects the appropriate processor based on feed type using the
// SupportsType() method (Strategy Pattern)
builder.Services.AddSingleton<IProcessorFactory, ProcessorFactory>();

// =============================================================================
// VALIDATION PROCESSORS (Strategy Pattern)
// =============================================================================
// Register feed-type-specific validation processors
// Each processor implements IValidationProcessor and defines which feed type
// it supports via the SupportsType() method
// The factory will automatically select the correct processor at runtime
builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();    // Validates Policy feeds
builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();   // Validates Billing feeds
builder.Services.AddScoped<IValidationProcessor, ClaimsValidationProcessor>();    // Validates Claims feeds

// =============================================================================
// STRONGLY-TYPED VALIDATION PROCESSORS
// =============================================================================
// Register strongly-typed validation processors that parse XML to typed models
// These provide better type safety and support for complex XML structures
builder.Services.AddScoped<ITypedValidationProcessor<PolicyFeedModel>, PolicyTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<BillingFeedModel>, BillingTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<ClaimsFeedModel>, ClaimsTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<PaymentFeedModel>, PaymentTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<EndorsementFeedModel>, EndorsementTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<CancellationFeedModel>, CancellationTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<RenewalFeedModel>, RenewalTypedValidationProcessor>();
builder.Services.AddScoped<ITypedValidationProcessor<BillableFeed>, BillableTypedValidationProcessor>();

// =============================================================================
// GENERIC PROCESSORS (Work with all feed types)
// =============================================================================
// These processors are generic and work with any feed type
// They use injected services to perform their operations
builder.Services.AddScoped<IEnrichmentProcessor, GenericEnrichmentProcessor>();   // Enriches data from parent company SDK
builder.Services.AddScoped<IMappingProcessor, GenericMappingProcessor>();         // Maps source fields to EIS target fields
builder.Services.AddScoped<IExecutionProcessor, GenericExecutionProcessor>();     // Executes EIS API integration

// =============================================================================
// CACHING
// =============================================================================
// Register in-memory cache for parent company SDK responses
// Used by ParentCompanyService with 60-minute TTL
builder.Services.AddMemoryCache();

// =============================================================================
// HTTP CLIENT WITH RESILIENCE POLICIES (Polly)
// =============================================================================
// Configure HTTP client for EIS API calls with:
// - Circuit Breaker: Opens after 5 consecutive failures, stays open for 30s
// - Retry with Jitter: 3 retries with exponential backoff + random jitter
// - Timeout: 60 seconds per request
builder.Services.AddHttpClient("EISClient", client =>
{
    // Attempt to set base URL from configuration (fallback to relative URLs if not set)
    var eisSettings = builder.Configuration.GetSection("EISIntegration").Get<EISSettings>();
    if (eisSettings?.Endpoints.TryGetValue("Billing", out var baseUrl) == true)
    {
        client.BaseAddress = new Uri(baseUrl);
    }
    client.Timeout = TimeSpan.FromSeconds(60); // Request timeout
})
.AddPolicyHandler((services, request) =>
    // Apply combined resilience policy (circuit breaker + retry)
    ResiliencePolicies.GetCombinedPolicy(services.GetRequiredService<ILogger<Program>>()));

// =============================================================================
// OBJECT MAPPING (Mapster)
// =============================================================================
// Register Mapster for object-to-object mapping
// Used for mapping domain models to EIS request DTOs
builder.Services.AddMappingServices();

// =============================================================================
// BILLABLE FEED PROCESSING (Event-Driven Batch Processing)
// =============================================================================
// Register services for BillableFeed batch processing:
// - Azure Data Lake Storage Gen2 integration
// - Extensible business validation framework
// - Dual notification system (NServiceBus + Event Grid)
builder.Services.AddBillableFeedProcessing(builder.Configuration);

// Register rejection repository for storing validation failures
builder.Services.AddScoped<IBillingItemRejectionRepository, BillingItemRejectionRepository>();

// Register Infrastructure DbContext (for batch processing entities)
builder.Services.AddDbContext<InsuranceEISDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// =============================================================================
// HEALTH CHECKS
// =============================================================================
// Configure health checks for monitoring system dependencies
// Accessible at /health endpoint
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty)  // SQL Server connectivity
    .AddCheck<ParentCompanyHealthCheck>("ParentCompany")  // Parent company SDK availability
    .AddCheck<EISHealthCheck>("EIS");                      // EIS API availability

// =============================================================================
// NSERVICEBUS CONFIGURATION (Saga Orchestration)
// =============================================================================
// Configure NServiceBus for distributed saga orchestration
// Supports multiple transports for different environments:
// - LearningTransport: Local development (in-memory, file-based)
// - SqlServerTransport: Realistic local testing (uses SQL Server LocalDB)
// - AzureServiceBus: Production (cloud-based messaging)
builder.Host.UseNServiceBus(context =>
{
    // Define the endpoint name (queue name)
    var endpointConfiguration = new EndpointConfiguration("InsuranceEIS");

    // -------------------------------------------------------------------------
    // TRANSPORT CONFIGURATION (Environment-Specific)
    // -------------------------------------------------------------------------
    // Select transport based on configuration (NServiceBus:TransportType)
    var transportType = context.Configuration.GetValue<string>("NServiceBus:TransportType") ?? "Learning";

    switch (transportType.ToLowerInvariant())
    {
        case "learning":
            // LEARNING TRANSPORT - For local development and quick testing
            // - No external dependencies required
            // - Messages stored as JSON files in .learningtransport directory
            // - Perfect for development and CI/CD pipelines
            // - Not suitable for production
            Log.Information("Using NServiceBus Learning Transport (local development mode)");
            var learningTransport = endpointConfiguration.UseTransport<LearningTransport>();

            // Optional: Configure storage directory (defaults to .learningtransport)
            var storageDir = context.Configuration.GetValue<string>("NServiceBus:LearningTransportStorageDirectory");
            if (!string.IsNullOrEmpty(storageDir))
            {
                learningTransport.StorageDirectory(storageDir);
            }
            break;

        case "sqlserver":
            // SQL SERVER TRANSPORT - For realistic local testing
            // - Uses SQL Server LocalDB (already configured)
            // - Messages stored in SQL tables (queues)
            // - Supports transactions and exactly-once processing
            // - Good for production-like local testing
            Log.Information("Using NServiceBus SQL Server Transport (local testing mode)");
            var sqlTransport = endpointConfiguration.UseTransport<SqlServerTransport>();
            sqlTransport.ConnectionString(context.Configuration.GetConnectionString("DefaultConnection"));

            // Use default schema for transport tables
            sqlTransport.DefaultSchema("nsb");

            // Configure transactions
            sqlTransport.Transactions(TransportTransactionMode.SendsAtomicWithReceive);
            break;

        case "azureservicebus":
            // AZURE SERVICE BUS TRANSPORT - For production
            // - Cloud-based messaging service
            // - High availability and scalability
            // - Supports advanced features (topics, subscriptions, dead-lettering)
            // - Requires Azure subscription
            Log.Information("Using NServiceBus Azure Service Bus Transport (production mode)");
            var azureTransport = endpointConfiguration.UseTransport<AzureServiceBusTransport>();
            azureTransport.ConnectionString(context.Configuration.GetConnectionString("AzureServiceBus"));
            break;

        default:
            throw new InvalidOperationException(
                $"Unknown transport type: {transportType}. Valid options: Learning, SqlServer, AzureServiceBus");
    }

    // -------------------------------------------------------------------------
    // SERIALIZATION: System.Text.Json
    // -------------------------------------------------------------------------
    // Configure JSON serialization for message bodies
    // Uses System.Text.Json (built-in, modern, high-performance)
    endpointConfiguration.UseSerialization<SystemJsonSerializer>();

    // -------------------------------------------------------------------------
    // PERSISTENCE: SQL Server (All Transports)
    // -------------------------------------------------------------------------
    // Configure SQL Server persistence for saga state storage
    // Saga state is persisted to survive service restarts and ensure exactly-once processing
    // Used by all transport types for consistency
    var persistence = endpointConfiguration.UsePersistence<SqlPersistence>();
    persistence.SqlDialect<SqlDialect.MsSqlServer>();  // Use SQL Server dialect
    persistence.ConnectionBuilder(() => new Microsoft.Data.SqlClient.SqlConnection(
        context.Configuration.GetConnectionString("DefaultConnection")));

    // -------------------------------------------------------------------------
    // INSTALLERS & ERROR HANDLING
    // -------------------------------------------------------------------------
    endpointConfiguration.EnableInstallers();                    // Auto-create required queues and tables
    endpointConfiguration.SendFailedMessagesTo("error");         // Dead-letter queue for failed messages
    endpointConfiguration.AuditProcessedMessagesTo("audit");     // Audit queue for successfully processed messages

    // -------------------------------------------------------------------------
    // RECOVERABILITY (Retry Policy)
    // -------------------------------------------------------------------------
    // Configure delayed retries for transient errors
    // Failed messages are retried 3 times with 10-second increments
    // After exhausting retries, messages are moved to error queue
    var recoverability = endpointConfiguration.Recoverability();
    recoverability.Delayed(delayed =>
    {
        delayed.NumberOfRetries(3);                      // Retry up to 3 times
        delayed.TimeIncrease(TimeSpan.FromSeconds(10));  // Increase delay by 10s each retry (10s, 20s, 30s)
    });

    return endpointConfiguration;
});

// =============================================================================
// BUILD APPLICATION
// =============================================================================
var app = builder.Build();

// =============================================================================
// MIDDLEWARE PIPELINE
// =============================================================================
// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    // Enable Swagger UI only in development for API documentation
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();  // Redirect HTTP to HTTPS
app.UseAuthentication();    // Enable authentication middleware (API key validation)
app.UseAuthorization();     // Enable authorization middleware
app.MapControllers();       // Map MVC controller routes
app.MapHealthChecks("/health");  // Expose health check endpoint at /health

// =============================================================================
// START APPLICATION
// =============================================================================
app.Run();

// =============================================================================
// INTEGRATION TEST SUPPORT
// =============================================================================
// Make the implicit Program class accessible for integration tests
// This allows WebApplicationFactory<Program> to bootstrap the application in tests
public partial class Program { }
