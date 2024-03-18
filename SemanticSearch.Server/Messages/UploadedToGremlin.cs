namespace SemanticSearch.Server.Messages
{
    public class UploadedToGremlin : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
