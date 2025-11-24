// =============================================================================
// DataLakeStorageService - Azure Data Lake Storage Gen2 Operations
// =============================================================================
// This service provides operations for reading files from Azure Data Lake
// Storage Gen2. It supports both connection string and managed identity
// authentication methods.
//
// FEATURES:
// - Download blob content as string or deserialized objects
// - Check blob existence
// - Get/set blob metadata
// - Archive processed files
// - Resilient retry policies via Polly (injected via HttpClientFactory)
// =============================================================================

using System.Text;
using System.Xml.Serialization;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InsuranceEIS.Application.Interfaces;
using InsuranceEIS.Domain.Models.Billable;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceEIS.Application.Services;

/// <summary>
/// Azure Data Lake Storage Gen2 service implementation
/// </summary>
public class DataLakeStorageService : IDataLakeStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly DataLakeStorageOptions _options;
    private readonly ILogger<DataLakeStorageService> _logger;

    public DataLakeStorageService(
        IOptions<DataLakeStorageOptions> options,
        ILogger<DataLakeStorageService> logger)
    {
        _options = options.Value;
        _logger = logger;

        // Initialize BlobServiceClient based on configuration
        _blobServiceClient = CreateBlobServiceClient();
    }

    /// <summary>
    /// Create BlobServiceClient based on configuration
    /// Supports connection string or managed identity authentication
    /// </summary>
    private BlobServiceClient CreateBlobServiceClient()
    {
        // If connection string is provided, use it (for local development)
        if (!string.IsNullOrEmpty(_options.ConnectionString))
        {
            _logger.LogInformation("Using connection string for Azure Blob Storage");
            return new BlobServiceClient(_options.ConnectionString);
        }

        // Otherwise, use managed identity (for production)
        if (_options.UseManagedIdentity && !string.IsNullOrEmpty(_options.StorageAccountName))
        {
            _logger.LogInformation("Using managed identity for Azure Blob Storage account: {Account}",
                _options.StorageAccountName);

            var blobServiceUri = new Uri($"https://{_options.StorageAccountName}.blob.core.windows.net");
            return new BlobServiceClient(blobServiceUri, new DefaultAzureCredential());
        }

        throw new InvalidOperationException(
            "Azure Data Lake Storage configuration is invalid. " +
            "Either provide a ConnectionString or set UseManagedIdentity=true with StorageAccountName.");
    }

    /// <inheritdoc />
    public async Task<string> DownloadBlobContentAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Downloading blob: {Container}/{Path}", containerName, blobPath);

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            var response = await blobClient.DownloadContentAsync(cancellationToken);

            var content = response.Value.Content.ToString();

            _logger.LogInformation(
                "Successfully downloaded blob: {Container}/{Path}, Size={Size} bytes",
                containerName, blobPath, content.Length);

            return content;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogWarning("Blob not found: {Container}/{Path}", containerName, blobPath);
            throw new FileNotFoundException($"Blob not found: {containerName}/{blobPath}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading blob: {Container}/{Path}", containerName, blobPath);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<BillableFeed?> DownloadBillableFeedAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var xmlContent = await DownloadBlobContentAsync(containerName, blobPath, cancellationToken);

            if (string.IsNullOrWhiteSpace(xmlContent))
            {
                _logger.LogWarning("Downloaded blob content is empty: {Container}/{Path}", containerName, blobPath);
                return null;
            }

            // Deserialize XML to BillableFeed
            var serializer = new System.Xml.Serialization.XmlSerializer(typeof(BillableFeed));
            using var reader = new StringReader(xmlContent);
            var feed = (BillableFeed?)serializer.Deserialize(reader);

            if (feed != null)
            {
                _logger.LogInformation(
                    "Deserialized BillableFeed: CorrelationId={CorrelationId}, ItemCount={ItemCount}",
                    feed.CorrelationId, feed.BillingDetails?.Count ?? 0);
            }

            return feed;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "XML deserialization error for blob: {Container}/{Path}", containerName, blobPath);
            throw new InvalidOperationException(
                $"Failed to deserialize BillableFeed from {containerName}/{blobPath}: {ex.Message}", ex);
        }
    }

    /// <inheritdoc />
    public async Task<bool> BlobExistsAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            return await blobClient.ExistsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking blob existence: {Container}/{Path}", containerName, blobPath);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IDictionary<string, string>> GetBlobMetadataAsync(
        string containerName,
        string blobPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            var properties = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);

            return properties.Value.Metadata;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting blob metadata: {Container}/{Path}", containerName, blobPath);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UploadBlobContentAsync(
        string containerName,
        string blobPath,
        string content,
        string contentType = "application/xml",
        IDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Uploading blob: {Container}/{Path}", containerName, blobPath);

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

            // Ensure container exists
            await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var blobClient = containerClient.GetBlobClient(blobPath);

            var uploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType
                },
                Metadata = metadata
            };

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            await blobClient.UploadAsync(stream, uploadOptions, cancellationToken);

            _logger.LogInformation(
                "Successfully uploaded blob: {Container}/{Path}, Size={Size} bytes",
                containerName, blobPath, content.Length);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading blob: {Container}/{Path}", containerName, blobPath);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task ArchiveBlobAsync(
        string sourceContainer,
        string sourcePath,
        string destinationContainer,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Archiving blob from {SourceContainer}/{SourcePath} to {DestContainer}/{DestPath}",
                sourceContainer, sourcePath, destinationContainer, destinationPath);

            var sourceContainerClient = _blobServiceClient.GetBlobContainerClient(sourceContainer);
            var sourceBlobClient = sourceContainerClient.GetBlobClient(sourcePath);

            var destContainerClient = _blobServiceClient.GetBlobContainerClient(destinationContainer);

            // Ensure destination container exists
            await destContainerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var destBlobClient = destContainerClient.GetBlobClient(destinationPath);

            // Copy blob to destination
            var copyOperation = await destBlobClient.StartCopyFromUriAsync(
                sourceBlobClient.Uri,
                cancellationToken: cancellationToken);

            // Wait for copy to complete
            await copyOperation.WaitForCompletionAsync(cancellationToken);

            // Delete source blob after successful copy
            await sourceBlobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Successfully archived blob from {SourceContainer}/{SourcePath} to {DestContainer}/{DestPath}",
                sourceContainer, sourcePath, destinationContainer, destinationPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error archiving blob from {SourceContainer}/{SourcePath} to {DestContainer}/{DestPath}",
                sourceContainer, sourcePath, destinationContainer, destinationPath);
            throw;
        }
    }
}
