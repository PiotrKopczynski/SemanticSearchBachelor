namespace SemanticSearch.Server.Messages
{
    public class RollbackedElastic : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
