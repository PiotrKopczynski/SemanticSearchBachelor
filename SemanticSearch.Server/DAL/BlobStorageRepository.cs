using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Server.DAL
{
    public class BlobStorageRepository : IBlobStorageRepository
    {
        private readonly BlobContainerClient _containerClient;
        private readonly ILogger<BlobStorageRepository> _logger;

        public BlobStorageRepository(IAzureStorageService azureStorageService,
            ILogger<BlobStorageRepository> logger)
        {
            _containerClient = azureStorageService.GetContainerClient();
            _logger = logger;
        }

        public async Task<GetBlobResult> GetBlob(string blobId)
        {
            // Client that allows the access to the blob using the blob name.
            // Creating a BlobClient does not make any service calls so no exceptions will be thrown.
            var blobClient = _containerClient.GetBlobClient(blobId);
            // The method below does not return null. 
            var result = await blobClient.OpenReadAsync();
            // Check whether the blob is empty
            if (result.Length == 0)
            {
                // TODO: Choose to handle this here or further up the stack.
                _logger.LogWarning("[AzureStorageService] The OpenReadAsync method inside GetBlob returned an empty blob for the blobID: {blobId}.", blobId);
            }
            var properties = await blobClient.GetPropertiesAsync();
            properties.Value.Metadata.TryGetValue("ContentType", out var contentType);

            return new GetBlobResult
            {
                Stream = result,
                ContentType = contentType ?? "application/octet-stream"
            };
        }

        public async Task UploadBlob(string blobId, IFormFile document)
        { // The method will check if the blob exists, if it does, it will be replaced. If not, the method
          // will create a temporary space until its uploaded.

            // Client that allows the access to the blob using the blob name.
            // Creating a BlobClient does not make any service calls so no exceptions will be thrown.
            var blobClient = _containerClient.GetBlobClient(blobId);

            // Convert the IFormFile to a stream and upload it to the storage.
            using (var stream = new MemoryStream())
            {
                await document.CopyToAsync(stream);
                // Resetting the memory stream position to the beginning to ensure that the entire content of the stream is sent to the storage.
                stream.Position = 0;

                await blobClient.UploadAsync(stream, overwrite: true); // Set overwrite to true for idempotency

                // Set the mime-type in the blob's metadata
                var metadata = new Dictionary<string, string>
                {
                    { "ContentType", document.ContentType }
                };

                await blobClient.SetMetadataAsync(metadata);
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

            // Delete the blob and all of its snapshots.
            var result = await blobClient.DeleteIfExistsAsync(snapshotsOption: DeleteSnapshotsOption.IncludeSnapshots);
            if (!result.Value)
            {
                _logger.LogWarning("[AzureStorageService] DeleteIfExistsAsync() failed either because the blob does not exist, or the operation failed" +
                    " for blobId: {blobId}.", blobId);
            }
            return result.Value;
        }
    }
}
