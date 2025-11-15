using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Application.Interfaces.Pipeline;

/// <summary>
/// Orchestrates the entire processing pipeline
/// </summary>
public interface IProcessingPipeline
{
    /// <summary>
    /// Execute the complete pipeline for a feed
    /// </summary>
    Task<PipelineExecutionResult> ExecuteAsync(
        Guid feedProcessingLogId,
        string feedIdentifier,
        FeedType feedType,
        string rawContent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Register a new pipeline step
    /// </summary>
    void RegisterStep<TInput, TOutput>(IPipelineStep<TInput, TOutput> step, int order);

    /// <summary>
    /// Get pipeline configuration for a feed type
    /// </summary>
    PipelineConfiguration GetConfiguration(FeedType feedType);
}

/// <summary>
/// Overall pipeline execution result
/// </summary>
public class PipelineExecutionResult
{
    public bool IsSuccess { get; set; }
    public string CurrentStep { get; set; } = string.Empty;
    public Dictionary<string, object> StepOutputs { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public int TotalProcessingTimeMs { get; set; }
}

/// <summary>
/// Pipeline configuration for a specific feed type
/// </summary>
public class PipelineConfiguration
{
    public FeedType FeedType { get; set; }
    public List<StepConfiguration> Steps { get; set; } = new();
    public int MaxRetries { get; set; } = 3;
    public Dictionary<string, int> StepTimeouts { get; set; } = new();
}

public class StepConfiguration
{
    public string StepName { get; set; } = string.Empty;
    public int Order { get; set; }
    public bool IsRequired { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 60;
    public bool EnableRetry { get; set; } = true;
}
