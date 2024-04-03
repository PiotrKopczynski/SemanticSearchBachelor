namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command that is sent if the upload to Elasticsearch was successful
    /// </summary>
    public class UploadedToElastic : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
