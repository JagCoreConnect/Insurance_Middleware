using NServiceBus;

namespace InsuranceEIS.Messages.Commands;

public class ExecuteEISIntegrationCommand : ICommand
{
    public Guid FeedProcessingLogId { get; set; }
    public string FeedIdentifier { get; set; } = string.Empty;
    public string MappedDataJson { get; set; } = string.Empty;
    public int FeedType { get; set; }
    public Guid CorrelationId { get; set; }
}
