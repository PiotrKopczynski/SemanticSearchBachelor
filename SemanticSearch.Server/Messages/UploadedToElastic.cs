namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Event that is published if the upload to Elasticsearch was successful
    /// </summary>
    public class UploadedToElastic : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
