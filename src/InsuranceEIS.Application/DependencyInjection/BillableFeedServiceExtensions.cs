// =============================================================================
// BillableFeedServiceExtensions - DI Registration for BillableFeed Processing
// =============================================================================
// Extension methods to register all services required for BillableFeed
// batch processing: validation, Data Lake storage, notifications, etc.
// =============================================================================

using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Application.Services;
using InsuranceEIS.Application.Validation.Framework;
using InsuranceEIS.Application.Validation.Rules;
using InsuranceEIS.Domain.Models.Billable;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InsuranceEIS.Application.DependencyInjection;

/// <summary>
/// Extension methods for registering BillableFeed processing services
/// </summary>
public static class BillableFeedServiceExtensions
{
    /// <summary>
    /// Add all BillableFeed processing services to the DI container
    /// </summary>
    public static IServiceCollection AddBillableFeedProcessing(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add Data Lake Storage service
        services.AddDataLakeStorage(configuration);

        // Add Notification service
        services.AddNotificationServices(configuration);

        // Add Validation services
        services.AddBillingDetailValidation(configuration);

        return services;
    }

    /// <summary>
    /// Add Azure Data Lake Storage services
    /// </summary>
    public static IServiceCollection AddDataLakeStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure options from appsettings.json
        services.Configure<DataLakeStorageOptions>(
            configuration.GetSection(DataLakeStorageOptions.SectionName));

        // Register service
        services.AddSingleton<IDataLakeStorageService, DataLakeStorageService>();

        return services;
    }

    /// <summary>
    /// Add Notification services (NServiceBus + Event Grid)
    /// </summary>
    public static IServiceCollection AddNotificationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure options from appsettings.json
        services.Configure<NotificationOptions>(
            configuration.GetSection(NotificationOptions.SectionName));

        // Register service
        services.AddSingleton<INotificationService, NotificationService>();

        return services;
    }

    /// <summary>
    /// Add BillingDetailType validation services
    /// </summary>
    public static IServiceCollection AddBillingDetailValidation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Load validation config from configuration or use defaults
        var validationConfig = new BillingDetailValidationConfig();
        var configSection = configuration.GetSection("BillingDetailValidation");

        if (configSection.Exists())
        {
            // Override defaults with configuration values
            var allowedOrgs = configSection.GetSection("AllowedOrganizations").Get<string[]>();
            if (allowedOrgs?.Any() == true)
            {
                validationConfig.AllowedOrganizations = new HashSet<string>(allowedOrgs, StringComparer.OrdinalIgnoreCase);
            }

            var allowedProducts = configSection.GetSection("AllowedProductLines").Get<string[]>();
            if (allowedProducts?.Any() == true)
            {
                validationConfig.AllowedProductLines = new HashSet<string>(allowedProducts, StringComparer.OrdinalIgnoreCase);
            }

            var allowedTxnTypes = configSection.GetSection("AllowedTransactionTypes").Get<string[]>();
            if (allowedTxnTypes?.Any() == true)
            {
                validationConfig.AllowedTransactionTypes = new HashSet<string>(allowedTxnTypes, StringComparer.OrdinalIgnoreCase);
            }

            validationConfig.MinimumInvoiceAmount = configSection.GetValue("MinimumInvoiceAmount", validationConfig.MinimumInvoiceAmount);
            validationConfig.MaximumInvoiceAmount = configSection.GetValue("MaximumInvoiceAmount", validationConfig.MaximumInvoiceAmount);
            validationConfig.AmountMatchTolerance = configSection.GetValue("AmountMatchTolerance", validationConfig.AmountMatchTolerance);
        }

        // Register validation services using the rules registration extension
        services.AddBillingDetailValidationRules(validationConfig);

        return services;
    }
}
