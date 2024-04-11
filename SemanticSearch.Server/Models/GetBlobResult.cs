namespace SemanticSearch.Server.Models
{
    /// <summary>
    /// A class representing the data returned by the GetBlob <see cref="Services.AzureStorageService.GetBlob(string)"/> method.
    /// </summary>
    public class GetBlobResult
    {
        public Stream? Stream { get; set; }
        public required string ContentType { get; set; }
    }
}
