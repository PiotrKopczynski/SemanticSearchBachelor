namespace SemanticSearch.Server.Services
{
    public interface IAzureStorageService
    {
        Task<Stream?> GetBlob(string blobName, string containerName);
        Task<List<string>?> GetAllBlobs(string containerName);
        Task<bool> UploadBlob(string blobName, string containerName, Stream stream);
        Task<bool> UploadBlobsInBatch(List<(string blobName, Stream stream)> blobs, string containerName);
        Task<bool> DeleteBlob(string blobName, string containerName);
    }
}
