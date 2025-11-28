using NServiceBus;

namespace InsuranceEIS.Messages.Events;

public class ValidationCompletedEvent : IEvent
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = new();

    // Legacy: Dictionary-based parsed data (backward compatibility)
    public Dictionary<string, object> ParsedData { get; set; } = new();

    // New: Strongly-typed parsed data stored as JSON
    public string? TypedParsedDataJson { get; set; }

    // Type information for deserializing TypedParsedDataJson
    public string? ParsedDataTypeName { get; set; }

    public Guid CorrelationId { get; set; }
}
