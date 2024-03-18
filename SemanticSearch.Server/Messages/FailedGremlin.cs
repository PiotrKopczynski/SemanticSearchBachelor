namespace SemanticSearch.Server.Messages
{
    public class FailedGremlin : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
