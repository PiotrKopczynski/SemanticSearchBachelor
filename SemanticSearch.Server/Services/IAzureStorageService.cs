using Azure.Storage.Blobs;
using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Services
{
    public interface IAzureStorageService
    {
        /// <summary>
        /// Function for getting a blob file.
        /// </summary>
        /// <returns>
        /// The blob container client which can be used to perform queries against Azure Blob Storage.
        /// </returns>
        BlobContainerClient GetContainerClient();
    }
}
