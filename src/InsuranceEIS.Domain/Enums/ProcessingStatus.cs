namespace InsuranceEIS.Domain.Enums;

public enum ProcessingStatus
{
    Received = 0,
    Validated = 1,
    Enriched = 2,
    Mapped = 3,
    Executed = 4,
    Completed = 5,
    Failed = 6,
    Compensating = 7,
    Compensated = 8,
    Processing = 9,
    TimedOut = 10,
    Downloading = 11
}
