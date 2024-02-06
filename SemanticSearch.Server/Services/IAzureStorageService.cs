namespace SemanticSearch.Server.Services
{
    public interface IAzureStorageService
    {
        Task<(Stream?, string?)> GetBlob(string blobID, string metadataKey, string containerName);
        Task<List<string>?> GetAllBlobs(string containerName);
        Task<bool> UploadBlob(string blobID, string blobName, string containerName, Stream stream);
        Task<bool> UploadBlobsInBatch(List<(string blobID, Stream stream)> blobs, string containerName);
        Task<bool> DeleteBlob(string blobID, string containerName);
    }
}
