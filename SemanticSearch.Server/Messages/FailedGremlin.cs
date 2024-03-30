namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Event that is published if the upload to Gremlin fails
    /// </summary>
    public class FailedGremlin : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
