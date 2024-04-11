using SemanticSearch.Server.Models;

namespace SemanticSearch.Server.Services
{
    public interface IAzureStorageService
    {
        /// <summary>
        /// Function for getting a blob file.
        /// </summary>
        /// <returns>
        /// Stream that will download the blob as the stream is read from. If the given <paramref name="blobId"/> does not exist,
        /// the method throws a <see cref="RequestFailedException"/> with a 404 status.
        /// </returns>
        /// <exception cref="RequestFailedException"></exception>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="AuthenticationFailedException"></exception>
        Task<GetBlobResult> GetBlob(string blobId);
        //Task<List<string>?> GetAllBlobs();
        /// <summary>
        /// Function for uploading a blob file. The method will check if the blob exists, if it does, 
        /// it will be replaced. If not, the method will create a temporary space until it is uploaded.
        /// </summary>
        /// <exception cref="RequestFailedException"></exception>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="AuthenticationFailedException"></exception>
        /// <exception cref="IOException"></exception>
        /// <exception cref="Exception"></exception>
        Task UploadBlob(string blobID, IFormFile document);
        Task UploadBlobsInBatch(List<(string blobId, IFormFile document)> blobs);
        /// <summary>
        /// Function for deleting a blob file.
        /// </summary>
        /// <returns>
        /// Boolean that is true if the blob was successfully deleted, and false if the blob that was to be deleted
        /// did not exist or the deletion failed.
        /// </returns>
        /// <exception cref="RequestFailedException"></exception>
        /// <exception cref="AuthenticationFailedException"></exception>
        Task<bool> DeleteBlob(string blobId);
    }
}
