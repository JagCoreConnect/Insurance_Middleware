// =============================================================================
// ServiceCollectionExtensions - Application Layer DI Registration
// =============================================================================
// Provides convention-based automatic registration of Application layer services
// by scanning the assembly for interfaces and their implementations.
// =============================================================================

using InsuranceEIS.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace InsuranceEIS.Application.DependencyInjection;

/// <summary>
/// Extension methods for automatic Application layer service registration
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Automatically registers all Application layer services by scanning the assembly.
    /// Discovers and registers:
    /// - Application Services (IXmlParserService, IDataEnrichmentService, etc.) - Scoped
    /// - Validation Processors (IValidationProcessor implementations) - Scoped
    /// - Typed Validation Processors (ITypedValidationProcessor&lt;T&gt; implementations) - Scoped
    /// - Generic Processors (IEnrichmentProcessor, IMappingProcessor, IExecutionProcessor) - Scoped
    /// - Factories (IProcessorFactory) - Singleton
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = typeof(IXmlParserService).Assembly;

        // Register application services (Scoped - per HTTP request)
        RegisterByConvention(services, assembly, "Service", ServiceLifetime.Scoped);

        // Register processors (Scoped - per HTTP request)
        RegisterByConvention(services, assembly, "Processor", ServiceLifetime.Scoped);

        // Register factories (Singleton - stateless, thread-safe)
        RegisterByConvention(services, assembly, "Factory", ServiceLifetime.Singleton);

        return services;
    }

    /// <summary>
    /// Registers types by naming convention (e.g., types ending with "Service", "Processor", "Factory")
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
                .Where(i => !i.IsGenericTypeDefinition)
                .ToList();

            if (interfaces.Count == 0)
                continue;

            // Register each interface
            foreach (var interfaceType in interfaces)
            {
                var descriptor = new ServiceDescriptor(interfaceType, implementationType, lifetime);
                services.Add(descriptor);
            }
        }
    }
}
