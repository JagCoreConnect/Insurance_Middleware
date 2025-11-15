using InsuranceEIS.Domain.Enums;

namespace InsuranceEIS.Application.Interfaces.Pipeline;

/// <summary>
/// Represents a single step in the processing pipeline
/// </summary>
public interface IPipelineStep<TInput, TOutput>
{
    /// <summary>
    /// Step name for logging and tracking
    /// </summary>
    string StepName { get; }

    /// <summary>
    /// Execute the pipeline step
    /// </summary>
    Task<PipelineStepResult<TOutput>> ExecuteAsync(TInput input, CancellationToken cancellationToken = default);

    /// <summary>
    /// Determine if this step can handle the given feed type
    /// </summary>
    bool CanHandle(FeedType feedType);

    /// <summary>
    /// Compensate/rollback if this step fails
    /// </summary>
    Task CompensateAsync(TInput input, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result from a pipeline step execution
/// </summary>
public class PipelineStepResult<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public bool IsTransientFailure { get; set; }
    public int ProcessingTimeMs { get; set; }
}
