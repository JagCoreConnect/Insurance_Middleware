using System.Text.Json;
using System.Text.Json.Serialization;

namespace InsuranceEIS.Application.Configuration;

/// <summary>
/// Provides standardized JSON serialization options used across the application
/// </summary>
/// <remarks>
/// CONSISTENCY BENEFITS:
/// - All JSON serialization uses same format (ISO 8601 dates, camelCase, etc.)
/// - Reduces bugs from inconsistent serialization/deserialization
/// - Single place to configure JSON behavior for entire application
///
/// CONFIGURATION:
/// - PropertyNamingPolicy: camelCase (JavaScript/JSON standard)
/// - Converters: String-based enum serialization (readable in logs/JSON)
/// - DateTimeFormat: ISO 8601 with milliseconds
/// - IgnoreNullValues: true (reduces payload size)
/// - WriteIndented: false (compact JSON for production)
/// </remarks>
public static class JsonSerializationOptions
{
    /// <summary>
    /// Default JSON serialization options for the application
    /// </summary>
    public static readonly JsonSerializerOptions Default = new()
    {
        // Use camelCase for property names (standard for JSON/JavaScript)
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,

        // Serialize enums as strings instead of integers (more readable)
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        },

        // Ignore null values to reduce payload size
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,

        // Don't write indented JSON in production (saves bandwidth)
        WriteIndented = false,

        // Allow trailing commas in JSON (more forgiving parser)
        AllowTrailingCommas = true,

        // Case-insensitive property matching during deserialization
        PropertyNameCaseInsensitive = true,

        // Handle reference loops gracefully
        ReferenceHandler = ReferenceHandler.IgnoreCycles,

        // Max depth to prevent stack overflow from deeply nested JSON
        MaxDepth = 64
    };

    /// <summary>
    /// JSON serialization options for debugging/logging (indented, readable)
    /// </summary>
    public static readonly JsonSerializerOptions Debug = new(Default)
    {
        WriteIndented = true
    };
}
