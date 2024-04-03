namespace SemanticSearch.Server.Messages
{
    /// <summary>
    /// Command that is sent if the upload to Gremlin fails
    /// </summary>
    public class FailedGremlin : ICommand
    {
        public required string DocumentId { get; set; }
    }
}
