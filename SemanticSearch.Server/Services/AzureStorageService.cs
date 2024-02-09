using Azure;
using Azure.AI.Vision.ImageAnalysis;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Elastic.Clients.Elasticsearch;
using System.Data.Common;

namespace SemanticSearch.Server.Services
{
    public class AzureStorageService : IAzureStorageService
    {
        private BlobServiceClient _blobServiceClient;
        private readonly ILogger<ImageAnalysisService> _logger; 

        public AzureStorageService(IConfiguration configuration,
            ILogger<ImageAnalysisService> logger)
        {
            var connectionString = configuration["AzureBlobStorage:connectionString"];
            _blobServiceClient = new BlobServiceClient(connectionString);
            _logger = logger;
        }

        public async Task<Stream?> GetBlob(string blobID, string containerName)
        {
            try
            {
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                // Client that allows the access to the file using the file name.
                var blobClient = containerClient.GetBlobClient(blobID);

                /*
                // Retrieve the metadata of the blob.
                var properties = await blobClient.GetPropertiesAsync();
                // Check if the blob has a key value pair with the correct name.
                if(properties.Value.Metadata.TryGetValue(_metadataKey, out string? blobName)) 
                { 
                    var blobStream = await blobClient.OpenReadAsync();
                    return (blobStream, blobName);
                }
                _logger.LogWarning("[AzureStorageService] GetBlob() returned nothing for blobName: {blobName}," +
                    " containerName: {containerName}.", blobID, containerName);
                return (null,null);
                */

                var result = await blobClient.OpenReadAsync();

                if (result == null || result.Length == 0)
                {
                    return null;
                }

                return result;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] GetBlob() failed for blobID: {blobID}," +
                    " containerName: {containerName}, Error message:{Message}", blobID, containerName, e.Message);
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

        public async Task<bool> UploadBlob(string blobID, string containerName, Stream stream)
        { // The method will check if the blob exists, if it does, it will be replaced. If not, the method
          // will create a temporary space until its uploaded.
            try
            {
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                // Client that allows the access to the file using the file name.
                var blobClient = containerClient.GetBlobClient(blobID);

                var result = await blobClient.UploadAsync(stream, overwrite:true);

                // Set metadata for the blob (Not needed anymore)
                /*await blobClient.SetMetadataAsync(metadata: new Dictionary<string,string>{
                    {_metadataKey, title}
                });*/

                if (result != null)
                {
                    return true;
                }
                else
                {
                    _logger.LogError("[AzureStorageService] UploadAsync() returned null for blobID: {blobID}, containerName: {containerName}.", blobID, containerName);
                    return false;
                }

            }
            catch (Exception e)
            {
                // Check for a specific exception.
                if (e.InnerException is RequestFailedException requestFailedException)
                {
                    _logger.LogError("[AzureStorageService] UploadBlob() failed because containerName: {containerName} was not found." +
                        " Error message:{Message}", containerName, e.Message);
                }
                else
                {
                    _logger.LogError("[AzureStorageService] UploadBlob() failed for blobID: {blobID}, containerName: {containerName}." +
                        " Error message:{Message}", blobID, containerName, e.Message);
                }
                return false;
            }
        }

        public Task<bool> UploadBlobsInBatch(List<(string blobID, Stream stream)> blobs, string containerName)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> DeleteBlob(string blobID, string containerName)
        {
            try
            {
                // Client that allows the access of data inside container.
                var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
                // Client that allows the access to the file using the file name.
                var blobClient = containerClient.GetBlobClient(blobID);

                // Delete the blob and all of its snapshots.
                var result = await blobClient.DeleteIfExistsAsync(snapshotsOption: DeleteSnapshotsOption.IncludeSnapshots);
                if (!result.Value)
                {
                    _logger.LogError("[AzureStorageService] DeleteIfExistsAsync() failed either because the blob does not exist, or the operation failed" +
                        " for blobName: {blobName}, containerName: {containerName}.", blobID, containerName);
                }
                return result.Value;
            }
            catch (Exception e)
            {
                _logger.LogError("[AzureStorageService] DeleteBlob() failed for blobID: {blobID}, containerName: {containerName}," +
                    " Error message:{Message}", blobID, containerName, e.Message);
                return false;
            }
        }
    }
}
