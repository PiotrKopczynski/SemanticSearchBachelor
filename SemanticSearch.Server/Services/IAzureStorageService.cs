namespace SemanticSearch.Server.Services
{
    public interface IAzureStorageService
    {
        Task<Stream?> GetBlob(string blobId);
        //Task<List<string>?> GetAllBlobs();
        Task UploadBlob(string blobID, IFormFile document);
        Task UploadBlobsInBatch(List<(string blobId, IFormFile document)> blobs);
        Task<bool> DeleteBlob(string blobId);
    }
}
