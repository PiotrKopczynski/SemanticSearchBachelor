namespace SemanticSearch.Server.Messages
{
    public class FailedElastic : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
