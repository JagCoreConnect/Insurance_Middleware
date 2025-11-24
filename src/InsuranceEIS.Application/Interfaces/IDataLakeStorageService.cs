// =============================================================================
// IDataLakeStorageService - Interface for Azure Data Lake Storage Gen2 Operations
// =============================================================================
// This interface defines operations for reading files from Azure Data Lake
// Storage Gen2, including blob content retrieval and metadata operations.
// =============================================================================

using InsuranceEIS.Domain.Models.Billable;

namespace InsuranceEIS.Application.Interfaces;

/// <summary>
/// Service interface for Azure Data Lake Storage Gen2 operations
/// </summary>
public interface IDataLakeStorageService
{
    /// <summary>
    /// Download blob content as a string
    /// </summary>
    /// <param name="containerName">Container name</param>
    /// <param name="blobPath">Blob path within the container</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Blob content as string</returns>
    Task<string> DownloadBlobContentAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Download and deserialize a BillableFeed from blob storage
    /// </summary>
    /// <param name="containerName">Container name</param>
    /// <param name="blobPath">Blob path within the container</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Deserialized BillableFeed object</returns>
    Task<BillableFeed?> DownloadBillableFeedAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if a blob exists
    /// </summary>
    /// <param name="containerName">Container name</param>
    /// <param name="blobPath">Blob path within the container</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if blob exists</returns>
    Task<bool> BlobExistsAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get blob metadata
    /// </summary>
    /// <param name="containerName">Container name</param>
    /// <param name="blobPath">Blob path within the container</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Dictionary of metadata key-value pairs</returns>
    Task<IDictionary<string, string>> GetBlobMetadataAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Upload content to blob storage (for archiving processed files)
    /// </summary>
    /// <param name="containerName">Container name</param>
    /// <param name="blobPath">Blob path within the container</param>
    /// <param name="content">Content to upload</param>
    /// <param name="contentType">Content type (e.g., application/xml)</param>
    /// <param name="metadata">Optional metadata</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task UploadBlobContentAsync(
        string containerName,
        string blobPath,
        string content,
        string contentType = "application/xml",
        IDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Move blob to archive location (copy + delete original)
    /// </summary>
    /// <param name="sourceContainer">Source container</param>
    /// <param name="sourcePath">Source blob path</param>
    /// <param name="destinationContainer">Destination container</param>
    /// <param name="destinationPath">Destination blob path</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task ArchiveBlobAsync(
        string sourceContainer,
        string sourcePath,
        string destinationContainer,
        string destinationPath,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Configuration options for Azure Data Lake Storage
/// </summary>
public class DataLakeStorageOptions
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "AzureDataLake";

    /// <summary>
    /// Storage account name (e.g., "mystorageaccount")
    /// </summary>
    public string StorageAccountName { get; set; } = string.Empty;

    /// <summary>
    /// Storage account connection string (alternative to account name + managed identity)
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Whether to use managed identity for authentication
    /// </summary>
    public bool UseManagedIdentity { get; set; } = true;

    /// <summary>
    /// Container name for incoming billable feeds
    /// </summary>
    public string IncomingContainer { get; set; } = "billable-feeds";

    /// <summary>
    /// Container name for processed/archived feeds
    /// </summary>
    public string ArchiveContainer { get; set; } = "processed-feeds";

    /// <summary>
    /// Container name for failed feeds
    /// </summary>
    public string FailedContainer { get; set; } = "failed-feeds";

    /// <summary>
    /// Allowed container names for processing
    /// </summary>
    public string[] AllowedContainers { get; set; } = { "billable-feeds", "billing-data" };

    /// <summary>
    /// Allowed path patterns for processing
    /// </summary>
    public string[] AllowedPathPatterns { get; set; } = { "*.xml", "billable/*.xml", "feeds/*.xml" };
}
