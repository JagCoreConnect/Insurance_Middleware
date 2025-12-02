// =============================================================================
// ServiceCollectionExtensions - Infrastructure Layer DI Registration
// =============================================================================
// Provides convention-based automatic registration of Infrastructure layer services
// by scanning the assembly for service and repository implementations.
// =============================================================================

using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace InsuranceEIS.Infrastructure.DependencyInjection;

/// <summary>
/// Extension methods for automatic Infrastructure layer service registration
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Automatically registers all Infrastructure layer services by scanning the assembly.
    /// Discovers and registers:
    /// - Infrastructure Services (ParentCompanyService, EISIntegrationService, etc.) - Scoped
    /// - Infrastructure Repositories (BillingItemRejectionRepository, etc.) - Scoped
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Register infrastructure services (Scoped - per HTTP request)
        RegisterByConvention(services, assembly, "Service", ServiceLifetime.Scoped);

        // Register infrastructure repositories (Scoped - tied to DbContext lifetime)
        RegisterByConvention(services, assembly, "Repository", ServiceLifetime.Scoped);

        return services;
    }

    /// <summary>
    /// Registers types by naming convention (e.g., types ending with "Service", "Repository")
    /// </summary>
    private static void RegisterByConvention(
        IServiceCollection services,
        Assembly assembly,
        string suffix,
        ServiceLifetime lifetime)
    {
        var types = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith(suffix))
            .ToList();

        foreach (var implementationType in types)
        {
            // Get all interfaces implemented by this type
            var interfaces = implementationType.GetInterfaces()
                .Where(i => i.Name.EndsWith(suffix))
                .ToList();

            foreach (var interfaceType in interfaces)
            {
                services.AddScoped(interfaceType, implementationType);
            }
        }
    }
}
