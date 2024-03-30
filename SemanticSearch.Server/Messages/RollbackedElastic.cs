namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Event that is published if a rollback in Elasticsearch was succsessful
    /// </summary>
    public class RollbackedElastic : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
