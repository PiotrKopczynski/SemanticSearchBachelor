namespace SemanticSearch.Server.Messages
{
    public class RollbackedBlob : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
