namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command that is sent if the upload to Elasticsearch fails
    /// </summary>
    public class FailedElastic : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
