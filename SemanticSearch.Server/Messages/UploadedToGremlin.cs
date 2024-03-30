namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Event that is published if the upload to Gremlin was successful
    /// </summary>
    public class UploadedToGremlin : IEvent
    {
        public required string DocumentId { get; set; }
    }
}
