namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Event that is published if the upload to Elasticsearch fails
    /// </summary>
    public class FailedElastic : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
