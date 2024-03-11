using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace SemanticSearch.Server.Services
{
    /// <summary>
    /// Service used for communicating with the Azure Blob Storage.
    /// This service implements CRUD operations for blobs.
    /// Method documentation is found in the interface.
    /// </summary>
    public class AzureStorageService : IAzureStorageService
    {
        private readonly ILogger<ImageAnalysisService> _logger;
        // Client that contains the reference to a container within the Blob Storage.
        private readonly BlobContainerClient _containerClient;
        public AzureStorageService(IConfiguration configuration,
            ILogger<ImageAnalysisService> logger)
        {
            _logger = logger;
            try
            {
                // Create an instance of the BlobServiceClient to retrieve the containerClient
                var blobServiceClient = new BlobServiceClient(configuration["AzureBlobStorage:ConnectionString"]);
                _containerClient = blobServiceClient.GetBlobContainerClient(configuration["AzureBlobStorage:ContainerName"]);
            }
            catch (ArgumentException e)
            {
                _logger.LogError("[AzureStorageService] Invalid configuration string provided in the constructor. Error message: {Message}", e.Message);
                throw;
            }
            catch (FormatException e)
            {
                _logger.LogError("[AzureStorageService] Invalid format on the configuration string provided in the constructor. Error message: {Message}", e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] Costructor failed with an unexpected exception. Error message: {Message}", e.Message);
                throw;
            }
        }

        public async Task<Stream?> GetBlob(string blobId)
        {
            // Client that allows the access to the blob using the blob name.
            // Creating a BlobClient does not make any service calls so no exceptions will be thrown.
            var blobClient = _containerClient.GetBlobClient(blobId);
            try
            {
                // The method below does not return null. 
                var result = await blobClient.OpenReadAsync();

                // Check whether the blob is empty
                if (result.Length == 0)
                {
                    // TODO: Choose to handle this here or further up the stack.
                    _logger.LogWarning("[AzureStorageService] The OpenReadAsync method inside GetBlob returned an empty blob for the blobID: {blobId}.", blobId);
                }
                return result;
            }
            catch (RequestFailedException e)
            {
                if (e.Status == 404)
                {
                    _logger.LogError("[AzureStorageService] Blob not found in GetBlob for blobId: {Message}. Error message:{Message}", blobId, e.Message);
                }
                _logger.LogError("[AzureStorageService] Request to Azure Storage service failed in GetBlob for blobId: {blobId}. Error message:{Message}", blobId, e.Message);
                throw;
            }
            catch (ArgumentException e)
            {
                _logger.LogError("[AzureStorageService] Invalid containerName or blobId: {blobId} provided in GetBlob. Error message:{Message}", blobId, e.Message);
                throw;
            }
            catch (AuthenticationFailedException e)
            {
                _logger.LogError("[AzureStorageService] Authentication to the AzureBlobService failed in GetBlob for blobId: {blobId}. Error message: {Message}", blobId, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] GetBlob() failed with an unexpected exception for blobID: {blobId}. Error message:{Message}", blobId, e.Message);
                throw;
            }
        }

        // The method below is possibly unnecessary
        /*public async Task<List<string>?> GetAllBlobs(string containerName)
        {
            try
            {
                //TODO: Add error handling
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

                var result = new List<string>();

                var blobs = containerClient.GetBlobsAsync();

                await foreach (var item in blobs)
                {
                    result.Add(item.Name);
                }

                return result;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] GetAllBlobs() failed for containerName: {containerName}, Error message:{Message}", containerName, e.Message);
                return null;
            }
           
        }*/
       
        public async Task UploadBlob(string blobId, IFormFile document)
        { // The method will check if the blob exists, if it does, it will be replaced. If not, the method
          // will create a temporary space until its uploaded.

            // Client that allows the access to the blob using the blob name.
            // Creating a BlobClient does not make any service calls so no exceptions will be thrown.
            var blobClient = _containerClient.GetBlobClient(blobId);
            try
            {      
                // Convert the IFormFile to a stream and upload it to the storage.
                using (var stream = new MemoryStream())
                {
                    await document.CopyToAsync(stream);
                    // Resetting the memory stream position to the beginning to ensure that the entire content of the stream is sent to the storage.
                    stream.Position = 0;
                    await blobClient.UploadAsync(stream, overwrite: true); // Set overwrite to true for idempotency
                }
            }
            catch (RequestFailedException e)
            {
                _logger.LogError("[AzureStorageService] Request to Azure Storage service failed in UploadBlob for blobId: {blobId}. Error message:{Message}", blobId, e.Message);
                throw;
            }
            catch (ArgumentException e)
            {
                _logger.LogError("[AzureStorageService] Invalid containerName or blobId: {blobId} provided in UploadBlob. Error message:{Message}", blobId, e.Message);
                throw;
            }
            catch (AuthenticationFailedException e)
            {
                _logger.LogError("[AzureStorageService] Authentication to the AzureBlobService failed in UploadBlob for blobId: {blobId}. Error message: {Message}", blobId, e.Message);
                throw;
            }
            catch (IOException e)
            {
                _logger.LogError("[AzureStorageService] UploadBlob encountered an error reading the file or writing to stream for blobId: {blobId}. Error message: {Message}", blobId, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] UploadBlob() failed with an unexpected exception for blobID: {blobID}. Error message:{Message}", blobId, e.Message);
                throw;
            }
        }

        public Task UploadBlobsInBatch(List<(string blobId, IFormFile document)> blobs)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> DeleteBlob(string blobId)
        // Function: The method deletes a blob and returns true if the blob was succesfully deleted,
        // or returns false if the blob that was to be deleted did not exist.
        {
            // Client that allows the access to the blob using the blob name.
            // Creating a BlobClient does not make any service calls so no exceptions will be thrown.
            var blobClient = _containerClient.GetBlobClient(blobId);
            try
            {
                // Delete the blob and all of its snapshots.
                var result = await blobClient.DeleteIfExistsAsync(snapshotsOption: DeleteSnapshotsOption.IncludeSnapshots);
                if (!result.Value)
                {
                    _logger.LogWarning("[AzureStorageService] DeleteIfExistsAsync() failed either because the blob does not exist, or the operation failed" +
                        " for blobId: {blobId}.", blobId);
                }
                return result.Value;
            }
            catch (RequestFailedException e)
            {
                _logger.LogError("[AzureStorageService] Request to Azure Storage service failed in DeleteBlob for blobId: {blobId}. Error message:{Message}", blobId, e.Message);
                throw;
            }
            catch (AuthenticationFailedException e)
            {
                _logger.LogError("[AzureStorageService] Authentication to the AzureBlobService failed in DeleteBlob for blobId: {blobId}. Error message: {Message}", blobId, e.Message);
                throw;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] DeleteBlob() failed with an unexpected exception for blobID: {blobID}. Error message:{Message}", blobId, e.Message);
                return false;
            }
        }
    }
}
