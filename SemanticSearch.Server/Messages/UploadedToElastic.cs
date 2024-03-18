namespace SemanticSearch.Server.Messages
{
    public class UploadedToElastic : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
