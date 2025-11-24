# InsuranceEIS.Mapping - Project Overview

## Purpose

**InsuranceEIS.Mapping** provides object-to-object mapping using Mapster (MIT licensed alternative to AutoMapper).

## Responsibilities

- ✅ Mapster configuration
- ✅ Domain model to EIS request mappings
- ✅ Dependency injection setup

## Project Structure

```
InsuranceEIS.Mapping/
├── MappingProfile.cs          # Mapster configurations
└── DependencyInjection.cs     # DI registration
```

## Core Components

### MappingProfile

Configures Mapster type adapters:

```csharp
public static class MappingProfile
{
    public static void Configure()
    {
        // PolicyDetails → EISPolicyRequest
        TypeAdapterConfig<PolicyDetails, EISPolicyRequest>
            .NewConfig()
            .Map(dest => dest.PolicyNumber, src => src.PolicyNumber)
            .Map(dest => dest.PolicyHolderName, src => src.PolicyHolderName)
            .Map(dest => dest.Coverages, src => src.Coverages.Adapt<List<EISCoverage>>());

        // Coverage → EISCoverage
        TypeAdapterConfig<Coverage, EISCoverage>
            .NewConfig()
            .Map(dest => dest.CoverageType, src => src.CoverageType)
            .Map(dest => dest.Limit, src => src.Limit);
    }
}
```

### Usage

```csharp
// In code
var eisRequest = policyDetails.Adapt<EISPolicyRequest>();
```

## DependencyInjection

```csharp
public static IServiceCollection AddMappingServices(this IServiceCollection services)
{
    var config = TypeAdapterConfig.GlobalSettings;
    config.Scan(Assembly.GetExecutingAssembly());

    MappingProfile.Configure();

    services.AddSingleton(config);
    services.AddScoped<IMapper, ServiceMapper>();

    return services;
}
```

**Register in Program.cs:**
```csharp
builder.Services.AddMappingServices();
```

## Advantages of Mapster

- **Performance**: Faster than AutoMapper
- **MIT License**: No licensing concerns
- **Code Generation**: Compile-time mapping
- **LINQ Support**: Can be used in LINQ queries

## Dependencies

- **Mapster** (7.4.0)
- **Mapster.DependencyInjection** (1.0.1)

---

**Target Framework**: net8.0
