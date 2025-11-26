// =============================================================================
// BatchCoordinatorSaga - Orchestrates BillableFeed Batch Processing
// =============================================================================
// This saga coordinates the processing of BillableFeed batches:
//
// PROCESSING WORKFLOW:
// 1. RECEIVE     - Event Grid notifies us of new file in Data Lake
// 2. DOWNLOAD    - Download and parse XML from Data Lake
// 3. DISPATCH    - Send ProcessBillingItemCommand for each item
// 4. TRACK       - Track completion of all items
// 5. COMPLETE    - Finalize batch and raise completion event
//
// KEY FEATURES:
// - Parallel processing of individual items via child sagas/handlers
// - Progress tracking for all items in batch
// - Aggregated results and statistics
// - Notification on completion (NServiceBus + Event Grid)
// - Archive processed files
// =============================================================================

using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Enums;
using InsuranceEIS.Domain.Models.Billable;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using InsuranceEIS.Messages.Timeouts;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga;

/// <summary>
/// Saga that coordinates batch processing of BillableFeed files
/// </summary>
public class BatchCoordinatorSaga : Saga<BatchCoordinatorSagaData>,
    IAmStartedByMessages<BillableFeedReceivedEvent>,       // Start when Event Grid notifies
    IHandleMessages<BillingItemValidatedEvent>,             // Track validated items
    IHandleMessages<BillingItemValidationFailedEvent>,      // Track failed validations
    IHandleMessages<BillingItemProcessedEvent>,             // Track processed items
    IHandleTimeouts<BatchProcessingTimeout>                 // Handle batch-level timeout
{
    private readonly IDataLakeStorageService _dataLakeService;
    private readonly ILogger<BatchCoordinatorSaga> _logger;

    public BatchCoordinatorSaga(
        IDataLakeStorageService dataLakeService,
        ILogger<BatchCoordinatorSaga> logger)
    {
        _dataLakeService = dataLakeService;
        _logger = logger;
    }

    /// <summary>
    /// Configure saga correlation mapping
    /// </summary>
    protected override void ConfigureHowToFindSaga(SagaPropertyMapper<BatchCoordinatorSagaData> mapper)
    {
        mapper.MapSaga(saga => saga.BatchId)
            .ToMessage<BillableFeedReceivedEvent>(msg => msg.BatchId)
            .ToMessage<BillingItemValidatedEvent>(msg => msg.BatchId)
            .ToMessage<BillingItemValidationFailedEvent>(msg => msg.BatchId)
            .ToMessage<BillingItemProcessedEvent>(msg => msg.BatchId);
    }

    /// <summary>
    /// STAGE 1: Handle incoming BillableFeed notification from Event Grid
    /// </summary>
    public async Task Handle(BillableFeedReceivedEvent message, IMessageHandlerContext context)
    {
        _logger.LogInformation(
            "BatchCoordinatorSaga started: BatchId={BatchId}, CorrelationId={CorrelationId}, BlobUrl={BlobUrl}",
            message.BatchId, message.CorrelationId, message.BlobUrl);

        // Initialize saga state
        Data.BatchId = message.BatchId;
        Data.CorrelationId = message.CorrelationId;
        Data.BlobUrl = message.BlobUrl;
        Data.ContainerName = message.ContainerName;
        Data.BlobPath = message.BlobPath;
        Data.ReceivedAt = message.ReceivedAt;
        Data.StartedAt = DateTime.UtcNow;
        Data.CurrentStatus = ProcessingStatus.Downloading;

        try
        {
            // Download and parse the BillableFeed from Azure Data Lake
            var billableFeed = await _dataLakeService.DownloadBillableFeedAsync(
                message.ContainerName,
                message.BlobPath);

            if (billableFeed == null || billableFeed.BillingDetails == null || !billableFeed.BillingDetails.Any())
            {
                _logger.LogWarning("BillableFeed is empty or invalid: BatchId={BatchId}", message.BatchId);
                Data.CurrentStatus = ProcessingStatus.Failed;
                Data.Warnings.Add("BillableFeed is empty or invalid");
                await RaiseCompletionEvent(context);
                MarkAsComplete();
                return;
            }

            // Update correlation ID from the file if available
            if (!string.IsNullOrEmpty(billableFeed.CorrelationId))
            {
                Data.CorrelationId = billableFeed.CorrelationId;
            }

            Data.TotalItems = billableFeed.BillingDetails.Count;
            Data.CurrentStatus = ProcessingStatus.Processing;

            _logger.LogInformation(
                "Dispatching {ItemCount} items for processing: BatchId={BatchId}",
                Data.TotalItems, message.BatchId);

            // Set batch-level timeout (e.g., 30 minutes for entire batch)
            await RequestTimeout<BatchProcessingTimeout>(
                context,
                TimeSpan.FromMinutes(30),
                new BatchProcessingTimeout
                {
                    BatchId = message.BatchId,
                    TimeoutAt = DateTime.UtcNow.AddMinutes(30)
                });

            // Dispatch commands to process each item
            for (int i = 0; i < billableFeed.BillingDetails.Count; i++)
            {
                var item = billableFeed.BillingDetails[i];
                var itemId = Guid.NewGuid();

                var processCommand = new ProcessBillingItemCommand
                {
                    BatchId = message.BatchId,
                    ItemId = itemId,
                    CorrelationId = Data.CorrelationId,
                    ItemIndex = i,
                    ItemDataJson = JsonSerializer.Serialize(item, JsonSerializationOptions.Default),
                    CreatedAt = DateTime.UtcNow
                };

                // Send command to process individual item
                await context.SendLocal(processCommand);

                _logger.LogDebug(
                    "Dispatched item {Index}/{Total}: ItemId={ItemId}, BatchId={BatchId}",
                    i + 1, Data.TotalItems, itemId, message.BatchId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error downloading/parsing BillableFeed: BatchId={BatchId}, BlobUrl={BlobUrl}",
                message.BatchId, message.BlobUrl);

            Data.CurrentStatus = ProcessingStatus.Failed;
            Data.Warnings.Add($"Error downloading file: {ex.Message}");
            await RaiseCompletionEvent(context);
            MarkAsComplete();
        }
    }

    /// <summary>
    /// Handle validated item notification
    /// </summary>
    public async Task Handle(BillingItemValidatedEvent message, IMessageHandlerContext context)
    {
        _logger.LogDebug(
            "Item validated: ItemId={ItemId}, BatchId={BatchId}",
            message.ItemId, message.BatchId);

        // Item validated - actual processing will follow
        // We track completion when BillingItemProcessedEvent arrives
    }

    /// <summary>
    /// Handle validation failure notification
    /// </summary>
    public async Task Handle(BillingItemValidationFailedEvent message, IMessageHandlerContext context)
    {
        _logger.LogWarning(
            "Item validation failed: ItemId={ItemId}, BatchId={BatchId}, Errors={ErrorCount}",
            message.ItemId, message.BatchId, message.ValidationErrors.Count);

        // Track failed item
        Data.ProcessedItemCount++;
        Data.FailedValidationCount++;
        Data.FailedValidationItemIds.Add(message.ItemId);

        // Check if batch is complete
        await CheckBatchCompletion(context);
    }

    /// <summary>
    /// Handle item processed notification
    /// </summary>
    public async Task Handle(BillingItemProcessedEvent message, IMessageHandlerContext context)
    {
        _logger.LogInformation(
            "Item processed: ItemId={ItemId}, BatchId={BatchId}",
            message.ItemId, message.BatchId);

        // Track successful item
        Data.ProcessedItemCount++;
        Data.SuccessfulItemCount++;
        Data.ProcessedItemIds.Add(message.ItemId);

        // Check if batch is complete
        await CheckBatchCompletion(context);
    }

    /// <summary>
    /// Handle batch timeout
    /// </summary>
    public async Task Timeout(BatchProcessingTimeout timeout, IMessageHandlerContext context)
    {
        _logger.LogWarning(
            "Batch processing timeout: BatchId={BatchId}, Processed={Processed}/{Total}",
            timeout.BatchId, Data.ProcessedItemCount, Data.TotalItems);

        Data.CurrentStatus = ProcessingStatus.TimedOut;
        Data.Warnings.Add($"Batch timed out after processing {Data.ProcessedItemCount}/{Data.TotalItems} items");

        await RaiseCompletionEvent(context);
        MarkAsComplete();
    }

    /// <summary>
    /// Check if all items have been processed and finalize batch
    /// </summary>
    private async Task CheckBatchCompletion(IMessageHandlerContext context)
    {
        if (!Data.IsComplete)
        {
            _logger.LogDebug(
                "Batch progress: {Processed}/{Total}, BatchId={BatchId}",
                Data.ProcessedItemCount, Data.TotalItems, Data.BatchId);
            return;
        }

        _logger.LogInformation(
            "Batch complete: BatchId={BatchId}, Success={Success}, Failed={Failed}, Total={Total}",
            Data.BatchId, Data.SuccessfulItemCount, Data.FailedValidationCount, Data.TotalItems);

        Data.CurrentStatus = ProcessingStatus.Completed;
        Data.CompletedAt = DateTime.UtcNow;

        // Archive the processed file
        try
        {
            var archivePath = $"processed/{DateTime.UtcNow:yyyy/MM/dd}/{Data.BatchId}/{Path.GetFileName(Data.BlobPath)}";
            await _dataLakeService.ArchiveBlobAsync(
                Data.ContainerName,
                Data.BlobPath,
                "processed-feeds",
                archivePath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to archive processed file: BatchId={BatchId}", Data.BatchId);
            Data.Warnings.Add($"Failed to archive file: {ex.Message}");
        }

        await RaiseCompletionEvent(context);
        MarkAsComplete();
    }

    /// <summary>
    /// Publish batch completion event
    /// </summary>
    private async Task RaiseCompletionEvent(IMessageHandlerContext context)
    {
        var completionEvent = new BatchProcessingCompletedEvent
        {
            BatchId = Data.BatchId,
            CorrelationId = Data.CorrelationId,
            TotalItems = Data.TotalItems,
            SuccessfulItems = Data.SuccessfulItemCount,
            FailedItems = Data.FailedValidationCount + Data.FailedProcessingCount,
            SkippedItems = Data.TotalItems - Data.ProcessedItemCount,
            StartedAt = Data.StartedAt ?? Data.ReceivedAt,
            CompletedAt = DateTime.UtcNow,
            BlobUrl = Data.BlobUrl
        };

        await context.Publish(completionEvent);

        _logger.LogInformation(
            "Published BatchProcessingCompletedEvent: BatchId={BatchId}, SuccessRate={SuccessRate:F1}%",
            Data.BatchId, Data.SuccessRate);
    }
}

/// <summary>
/// Timeout message for batch processing
/// </summary>
public class BatchProcessingTimeout
{
    public Guid BatchId { get; set; }
    public DateTime TimeoutAt { get; set; }
}
