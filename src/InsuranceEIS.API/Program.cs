using InsuranceEIS.API;
using InsuranceEIS.Application.Factories;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Interfaces.Factories;
using InsuranceEIS.Application.Interfaces.Processors;
using InsuranceEIS.Application.Processors;
using InsuranceEIS.Application.Services;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Infrastructure.Configuration;
using InsuranceEIS.Infrastructure.EIS;
using InsuranceEIS.Infrastructure.ParentCompany;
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

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/insuranceeis-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<ParentCompanySettings>(
    builder.Configuration.GetSection("ParentCompanySDK"));
builder.Services.Configure<EISSettings>(
    builder.Configuration.GetSection("EISIntegration"));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IFeedProcessingLogRepository, FeedProcessingLogRepository>();
builder.Services.AddScoped<IMappingConfigurationRepository, MappingConfigurationRepository>();
builder.Services.AddScoped<IEnrichmentCacheRepository, EnrichmentCacheRepository>();

builder.Services.AddScoped<IXmlParserService, XmlParserService>();
builder.Services.AddScoped<IDataEnrichmentService, DataEnrichmentService>();
builder.Services.AddScoped<IMappingService, MappingService>();
builder.Services.AddScoped<IParentCompanyService, ParentCompanyService>();
builder.Services.AddScoped<IEISIntegrationService, EISIntegrationService>();

// Register Generic Processor Factory
builder.Services.AddSingleton<IProcessorFactory, ProcessorFactory>();

// Register Validation Processors (Strategy Pattern)
builder.Services.AddScoped<IValidationProcessor, PolicyValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, BillingValidationProcessor>();
builder.Services.AddScoped<IValidationProcessor, ClaimsValidationProcessor>();

// Register Enrichment Processors
builder.Services.AddScoped<IEnrichmentProcessor, GenericEnrichmentProcessor>();

// Register Mapping Processors
builder.Services.AddScoped<IMappingProcessor, GenericMappingProcessor>();

// Register Execution Processors
builder.Services.AddScoped<IExecutionProcessor, GenericExecutionProcessor>();

builder.Services.AddMemoryCache();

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
    ResiliencePolicies.GetCombinedPolicy(services.GetRequiredService<ILogger<Program>>()));

builder.Services.AddMappingServices();

builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty)
    .AddCheck<ParentCompanyHealthCheck>("ParentCompany")
    .AddCheck<EISHealthCheck>("EIS");

builder.Host.UseNServiceBus(context =>
{
    var endpointConfiguration = new EndpointConfiguration("InsuranceEIS");

    var transport = endpointConfiguration.UseTransport<AzureServiceBusTransport>();
    transport.ConnectionString(context.Configuration.GetConnectionString("AzureServiceBus"));

    var persistence = endpointConfiguration.UsePersistence<SqlPersistence>();
    persistence.SqlDialect<SqlDialect.MsSqlServer>();
    persistence.ConnectionBuilder(() => new Microsoft.Data.SqlClient.SqlConnection(
        context.Configuration.GetConnectionString("DefaultConnection")));

    endpointConfiguration.EnableInstallers();
    endpointConfiguration.SendFailedMessagesTo("error");
    endpointConfiguration.AuditProcessedMessagesTo("audit");

    var recoverability = endpointConfiguration.Recoverability();
    recoverability.Delayed(delayed =>
    {
        delayed.NumberOfRetries(3);
        delayed.TimeIncrease(TimeSpan.FromSeconds(10));
    });

    return endpointConfiguration;
});

var app = builder.Build();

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

// Make the implicit Program class accessible for integration tests
public partial class Program { }
