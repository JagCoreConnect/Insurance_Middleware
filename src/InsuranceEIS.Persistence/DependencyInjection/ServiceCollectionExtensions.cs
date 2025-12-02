// =============================================================================
// ServiceCollectionExtensions - Persistence Layer DI Registration
// =============================================================================
// Provides convention-based automatic registration of Persistence layer services
// by scanning the assembly for repository implementations.
// =============================================================================

using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace InsuranceEIS.Persistence.DependencyInjection;

/// <summary>
/// Extension methods for automatic Persistence layer service registration
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Automatically registers all Persistence layer repositories by scanning the assembly.
    /// Discovers and registers all repository implementations as Scoped services
    /// (Scoped lifetime is required since repositories depend on DbContext)
    /// </summary>
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Register all repositories (Scoped - tied to DbContext lifetime)
        RegisterRepositories(services, assembly);

        return services;
    }

    /// <summary>
    /// Registers all repository implementations by scanning for types ending with "Repository"
    /// </summary>
    private static void RegisterRepositories(IServiceCollection services, Assembly assembly)
    {
        var repositoryTypes = assembly.GetTypes()
            .Where(t => t.IsClass
                && !t.IsAbstract
                && t.Name.EndsWith("Repository")
                && t.Name != "Repository") // Exclude generic base Repository class
            .ToList();

        foreach (var implementationType in repositoryTypes)
        {
            // Get all interfaces implemented by this type
            var interfaces = implementationType.GetInterfaces()
                .Where(i => i.Name.EndsWith("Repository"))
                .ToList();

            foreach (var interfaceType in interfaces)
            {
                services.AddScoped(interfaceType, implementationType);
            }
        }
    }
}
