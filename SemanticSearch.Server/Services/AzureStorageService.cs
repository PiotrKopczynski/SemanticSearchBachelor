using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Models;
using System.Data.Common;

namespace SemanticSearch.Server.Services
{
    /// <summary>
    /// Service used setting up communicating with the Azure Blob Storage.
    /// </summary>
    public class AzureStorageService : IAzureStorageService
    {
        // Client that contains the reference to a container within the Blob Storage.
        private readonly BlobContainerClient _containerClient;
        public AzureStorageService(IConfiguration configuration)
        {
            try
            {
                string connectionString = configuration["AzureBlobStorage:ConnectionString"] ??
                    throw new ApplicationConfigurationException("The connectionString configuretion was null.");
                // Create an instance of the BlobServiceClient to retrieve the containerClient
                var blobServiceClient = new BlobServiceClient(connectionString);
                _containerClient = blobServiceClient.GetBlobContainerClient(configuration["AzureBlobStorage:ContainerName"]);
            }
            catch (Exception e)
            {
                throw new GremlinServiceException("Failed to create the _containerClient client.", e);
            }
        }

        public BlobContainerClient GetContainerClient()
        {
            return _containerClient;
        }
    }
}
