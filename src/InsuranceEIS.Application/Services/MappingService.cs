using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Domain.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace InsuranceEIS.Application.Services;

public class MappingService : IMappingService
{
    private readonly IMappingConfigurationRepository _mappingRepository;
    private readonly ILogger<MappingService> _logger;
    private readonly Dictionary<FeedType, List<Domain.Entities.MappingConfiguration>> _cachedMappings = new();

    public MappingService(
        IMappingConfigurationRepository mappingRepository,
        ILogger<MappingService> logger)
    {
        _mappingRepository = mappingRepository;
        _logger = logger;
    }

    public async Task<object> MapToEISFormatAsync(
        EnrichedFeedData enrichedData,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting mapping for feed type {FeedType}", feedType);

        await LoadMappingConfigurationsAsync(feedType, cancellationToken);

        var mappedData = new Dictionary<string, object>();

        if (!_cachedMappings.TryGetValue(feedType, out var mappings))
        {
            _logger.LogWarning("No mappings found for feed type {FeedType}", feedType);
            return mappedData;
        }

        foreach (var mapping in mappings.OrderBy(m => m.Order))
        {
            try
            {
                var value = ExtractValue(enrichedData, mapping.SourceField);

                if (value == null && mapping.IsRequired)
                {
                    value = mapping.DefaultValue;
                }

                if (!string.IsNullOrEmpty(mapping.TransformRule))
                {
                    value = ApplyTransform(value, mapping.TransformRule);
                }

                if (value != null)
                {
                    mappedData[mapping.TargetField] = value;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to map field {SourceField} to {TargetField}",
                    mapping.SourceField, mapping.TargetField);
            }
        }

        _logger.LogInformation("Mapping completed. Mapped {Count} fields", mappedData.Count);
        return mappedData;
    }

    public async Task LoadMappingConfigurationsAsync(FeedType feedType, CancellationToken cancellationToken = default)
    {
        if (_cachedMappings.ContainsKey(feedType))
        {
            return;
        }

        var mappings = await _mappingRepository.GetActiveMappingsAsync(feedType, cancellationToken);
        _cachedMappings[feedType] = mappings.ToList();

        _logger.LogInformation("Loaded {Count} mappings for feed type {FeedType}",
            _cachedMappings[feedType].Count, feedType);
    }

    private object? ExtractValue(EnrichedFeedData enrichedData, string sourceField)
    {
        var parts = sourceField.Split('.');

        if (parts.Length == 1 && enrichedData.OriginalData.TryGetValue(sourceField, out var value))
        {
            return value;
        }

        if (parts[0] == "PolicyDetails" && enrichedData.PolicyDetails != null)
        {
            return GetPropertyValue(enrichedData.PolicyDetails, parts.Skip(1).ToArray());
        }

        if (parts[0] == "CustomerInfo" && enrichedData.CustomerInfo != null)
        {
            return GetPropertyValue(enrichedData.CustomerInfo, parts.Skip(1).ToArray());
        }

        foreach (var kvp in enrichedData.OriginalData)
        {
            if (kvp.Key.Contains(sourceField))
            {
                return kvp.Value;
            }
        }

        return null;
    }

    private object? GetPropertyValue(object obj, string[] propertyPath)
    {
        var current = obj;

        foreach (var prop in propertyPath)
        {
            if (current == null) return null;

            var property = current.GetType().GetProperty(prop);
            if (property == null) return null;

            current = property.GetValue(current);
        }

        return current;
    }

    private object? ApplyTransform(object? value, string transformRule)
    {
        if (value == null) return null;

        return transformRule.ToLowerInvariant() switch
        {
            "uppercase" => value.ToString()?.ToUpperInvariant(),
            "lowercase" => value.ToString()?.ToLowerInvariant(),
            "trim" => value.ToString()?.Trim(),
            "dateformat" => DateTime.TryParse(value.ToString(), out var dt) ? dt.ToString("yyyy-MM-dd") : value,
            _ => value
        };
    }
}
