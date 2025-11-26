// =============================================================================
// BillingItemHandler - Processes Individual BillingDetailType Items
// =============================================================================
// This handler processes individual BillingDetailType items from a batch:
//
// PROCESSING WORKFLOW:
// 1. Deserialize item from JSON
// 2. Run business validation rules
// 3. If valid: process item and publish success event
// 4. If invalid: store rejection and publish failure event
//
// KEY FEATURES:
// - Uses extensible validation framework
// - Stores invalid items to database (NOT DLQ!)
// - Publishes appropriate events for saga tracking
// =============================================================================

using System.Text.Json;
using InsuranceEIS.Application.Configuration;
using InsuranceEIS.Application.Validation.Framework;
using InsuranceEIS.Domain.Interfaces;
using InsuranceEIS.Domain.Models.Billable;
using InsuranceEIS.Messages.Commands;
using InsuranceEIS.Messages.Events;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace InsuranceEIS.Saga.Handlers;

/// <summary>
/// Handler for processing individual BillingDetailType items
/// </summary>
public class BillingItemHandler :
    IHandleMessages<ProcessBillingItemCommand>,
    IHandleMessages<ValidateBillingItemCommand>
{
    private readonly IValidationRuleEngine<BillingDetailType> _validationEngine;
    private readonly IBillingItemRejectionRepository _rejectionRepository;
    private readonly ILogger<BillingItemHandler> _logger;

    public BillingItemHandler(
        IValidationRuleEngine<BillingDetailType> validationEngine,
        IBillingItemRejectionRepository rejectionRepository,
        ILogger<BillingItemHandler> logger)
    {
        _validationEngine = validationEngine;
        _rejectionRepository = rejectionRepository;
        _logger = logger;
    }

    /// <summary>
    /// Process a billing item - validate and process if valid
    /// </summary>
    public async Task Handle(ProcessBillingItemCommand message, IMessageHandlerContext context)
    {
        _logger.LogDebug(
            "Processing billing item: ItemId={ItemId}, BatchId={BatchId}, Index={Index}",
            message.ItemId, message.BatchId, message.ItemIndex);

        try
        {
            // Deserialize the billing item
            var billingItem = JsonSerializer.Deserialize<BillingDetailType>(message.ItemDataJson);

            if (billingItem == null)
            {
                _logger.LogError("Failed to deserialize billing item: ItemId={ItemId}", message.ItemId);
                await PublishValidationFailure(context, message, new List<ValidationErrorDetail>
                {
                    new ValidationErrorDetail
                    {
                        RuleId = "Deserialization",
                        Field = "ItemDataJson",
                        Message = "Failed to deserialize billing item",
                        Severity = "Error"
                    }
                });
                return;
            }

            // Create validation context
            var validationContext = new ValidationContext
            {
                CorrelationId = message.CorrelationId,
                Data =
                {
                    ["BatchId"] = message.BatchId.ToString(),
                    ["ItemId"] = message.ItemId.ToString(),
                    ["ItemIndex"] = message.ItemIndex.ToString()
                }
            };

            // Run validation rules
            var validationResult = await _validationEngine.ValidateAsync(billingItem, validationContext);

            if (!validationResult.IsValid)
            {
                _logger.LogWarning(
                    "Validation failed for item: ItemId={ItemId}, ErrorCount={ErrorCount}",
                    message.ItemId, validationResult.Errors.Count);

                // Convert validation results to event details
                var errorDetails = validationResult.Errors.Select(e => new ValidationErrorDetail
                {
                    RuleId = e.RuleId,
                    Field = e.FailedFields.FirstOrDefault() ?? string.Empty,
                    Message = e.ErrorMessage ?? string.Empty,
                    Severity = e.Severity.ToString()
                }).ToList();

                // Store rejection in database (NOT DLQ!)
                await StoreRejection(message, billingItem, validationResult);

                // Publish validation failure event
                await PublishValidationFailure(context, message, errorDetails, billingItem);
                return;
            }

            // Validation passed - process the item
            _logger.LogInformation(
                "Validation passed for item: ItemId={ItemId}, Organization={Org}, ProductLine={ProductLine}",
                message.ItemId, billingItem.Organization, billingItem.ProductLine);

            // Publish validation success event
            var validatedEvent = new BillingItemValidatedEvent
            {
                BatchId = message.BatchId,
                ItemId = message.ItemId,
                CorrelationId = message.CorrelationId,
                ItemIdentifier = billingItem.GetUniqueIdentifier(),
                Organization = billingItem.Organization,
                ProductLine = billingItem.ProductLine,
                TransactionType = billingItem.TransactionType,
                ValidatedAt = DateTime.UtcNow
            };

            await context.Publish(validatedEvent);

            // TODO: Add actual processing logic here
            // For now, we'll simulate successful processing
            await ProcessValidItem(billingItem, message, context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing billing item: ItemId={ItemId}", message.ItemId);

            await PublishValidationFailure(context, message, new List<ValidationErrorDetail>
            {
                new ValidationErrorDetail
                {
                    RuleId = "ProcessingError",
                    Field = "Unknown",
                    Message = $"Processing error: {ex.Message}",
                    Severity = "Error"
                }
            });
        }
    }

    /// <summary>
    /// Handle explicit validation command
    /// </summary>
    public async Task Handle(ValidateBillingItemCommand message, IMessageHandlerContext context)
    {
        // Convert to ProcessBillingItemCommand and handle
        var processCommand = new ProcessBillingItemCommand
        {
            BatchId = message.BatchId,
            ItemId = message.ItemId,
            CorrelationId = message.CorrelationId,
            ItemIndex = 0,
            ItemDataJson = message.ItemDataJson,
            CreatedAt = DateTime.UtcNow
        };

        await Handle(processCommand, context);
    }

    /// <summary>
    /// Process a valid billing item
    /// </summary>
    private async Task ProcessValidItem(
        BillingDetailType billingItem,
        ProcessBillingItemCommand message,
        IMessageHandlerContext context)
    {
        try
        {
            // TODO: Implement actual processing logic:
            // - Call downstream services
            // - Update databases
            // - Transform data
            // For now, we simulate successful processing

            _logger.LogInformation(
                "Successfully processed item: ItemId={ItemId}, TransactionType={TxnType}",
                message.ItemId, billingItem.TransactionType);

            // Publish processed event
            var processedEvent = new BillingItemProcessedEvent
            {
                BatchId = message.BatchId,
                ItemId = message.ItemId,
                CorrelationId = message.CorrelationId,
                ItemIdentifier = billingItem.GetUniqueIdentifier(),
                ProcessedAt = DateTime.UtcNow,
                ResultData = JsonSerializer.Serialize(new
                {
                    Status = "Processed",
                    Organization = billingItem.Organization,
                    ProductLine = billingItem.ProductLine,
                    TransactionType = billingItem.TransactionType,
                    InvoiceCount = billingItem.Invoices?.Count ?? 0
                }, JsonSerializationOptions.Default)
            };

            await context.Publish(processedEvent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ProcessValidItem: ItemId={ItemId}", message.ItemId);
            throw;
        }
    }

    /// <summary>
    /// Store rejected item in database
    /// </summary>
    private async Task StoreRejection(
        ProcessBillingItemCommand message,
        BillingDetailType billingItem,
        ValidationResult validationResult)
    {
        try
        {
            await _rejectionRepository.AddRejectionAsync(
                message.BatchId,
                message.ItemId,
                message.CorrelationId,
                billingItem.GetUniqueIdentifier(),
                billingItem.Organization,
                billingItem.ProductLine,
                billingItem.TransactionType,
                message.ItemDataJson,
                validationResult.Errors.Select(e => new
                {
                    e.RuleId,
                    Field = e.FailedFields.FirstOrDefault() ?? string.Empty,
                    Message = e.ErrorMessage ?? string.Empty,
                    Severity = e.Severity.ToString()
                }).ToList());

            _logger.LogDebug(
                "Stored rejection for item: ItemId={ItemId}, BatchId={BatchId}",
                message.ItemId, message.BatchId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store rejection: ItemId={ItemId}", message.ItemId);
            // Don't rethrow - we still want to publish the failure event
        }
    }

    /// <summary>
    /// Publish validation failure event
    /// </summary>
    private async Task PublishValidationFailure(
        IMessageHandlerContext context,
        ProcessBillingItemCommand message,
        List<ValidationErrorDetail> errors,
        BillingDetailType? billingItem = null)
    {
        var failedEvent = new BillingItemValidationFailedEvent
        {
            BatchId = message.BatchId,
            ItemId = message.ItemId,
            CorrelationId = message.CorrelationId,
            ItemIdentifier = billingItem?.GetUniqueIdentifier() ?? $"Item-{message.ItemIndex}",
            Organization = billingItem?.Organization ?? string.Empty,
            ProductLine = billingItem?.ProductLine ?? string.Empty,
            ValidationErrors = errors,
            FailedAt = DateTime.UtcNow
        };

        await context.Publish(failedEvent);

        _logger.LogDebug(
            "Published validation failure: ItemId={ItemId}, BatchId={BatchId}",
            message.ItemId, message.BatchId);
    }
}
