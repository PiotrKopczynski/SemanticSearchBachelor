namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command that is sent if the upload to Gremlin was successful
    /// </summary>
    public class UploadedToGremlin : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
