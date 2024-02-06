using Azure;
using Azure.AI.Vision.ImageAnalysis;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.Data.Common;

namespace SemanticSearch.Server.Services
{
    public class AzureStorageService : IAzureStorageService
    {
        private BlobServiceClient _blobServiceClient;
        private readonly ILogger<ImageAnalysisService> _logger;

        public AzureStorageService(BlobServiceClient blobServiceClient, ILogger<ImageAnalysisService> logger)
        {
            _blobServiceClient = blobServiceClient;
            _logger = logger;
        }

        public async Task<Stream?> GetBlob(string blobName, string containerName)
        {
            try
            {
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                // Client that allows the access to the file using the file name.
                var blobClient = containerClient.GetBlobClient(blobName);

                var response = await blobClient.OpenReadAsync();
                return response;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] GetBlob() failed for blobName: {blobName}, containerName: {containerName}, Error message:{Message}", blobName, containerName, e.Message);
                return null;
            }
        }

        public async Task<List<string>?> GetAllBlobs(string containerName)
        {
            try
            {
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
           
        }

        public async Task<bool> UploadBlob(string blobName, string containerName, Stream stream)
        { // The method will check if the blob exists, if it does, it will be replaced. If not, the method
          // will create a temporary space until its uploaded.
            try
            {
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                // Client that allows the access to the file using the file name.
                var blobClient = containerClient.GetBlobClient(blobName);

                /* Add options if needed.
                var blobUploadOptions = new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions
                    {
                        
                    }
                }*/
                var result = await blobClient.UploadAsync(stream);
                if (result != null)
                {
                    return true;
                }
                return false;

            }
            catch (Exception e)
            {
                if (e.InnerException is RequestFailedException requestFailedException)
                {
                    _logger.LogError("[AzureStorageService] UploadBlob() failed because containerName: {containerName} was not found. Error message:{Message}", containerName, e.Message);
                }
                else
                {
                    _logger.LogError("[AzureStorageService] UploadBlob() failed for blobName: {blobName}, containerName: {containerName}, Error message:{Message}", blobName, containerName, e.Message);
                }
                return false;
            }
        }

        public Task<bool> UploadBlobsInBatch(List<(string blobName, Stream stream)> blobs, string containerName)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> DeleteBlob(string blobName, string containerName)
        {
            try
            {
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                // Client that allows the access to the file using the file name.
                var blobClient = containerClient.GetBlobClient(blobName);

                return await blobClient.DeleteIfExistsAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] DeleteBlob() failed for blobName: {blobName}, containerName: {containerName}, Error message:{Message}", blobName, containerName, e.Message);
                return false;
            }
        }
    }
}
