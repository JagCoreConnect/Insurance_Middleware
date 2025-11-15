using InsuranceEIS.Domain.Models;
using InsuranceEIS.Infrastructure.EIS.Models;
using Mapster;

namespace InsuranceEIS.Mapping;

public static class MappingProfile
{
    public static void Configure()
    {
        TypeAdapterConfig<PolicyDetails, EISPolicyRequest>
            .NewConfig()
            .Map(dest => dest.PolicyNumber, src => src.PolicyNumber)
            .Map(dest => dest.PolicyHolderName, src => src.PolicyHolderName)
            .Map(dest => dest.EffectiveDate, src => src.EffectiveDate)
            .Map(dest => dest.ExpirationDate, src => src.ExpirationDate)
            .Map(dest => dest.Premium, src => src.Premium)
            .Map(dest => dest.Coverages, src => src.Coverages.Adapt<List<EISCoverage>>());

        TypeAdapterConfig<Coverage, EISCoverage>
            .NewConfig()
            .Map(dest => dest.CoverageType, src => src.CoverageType)
            .Map(dest => dest.Limit, src => src.Limit)
            .Map(dest => dest.Deductible, src => src.Deductible);
    }
}
